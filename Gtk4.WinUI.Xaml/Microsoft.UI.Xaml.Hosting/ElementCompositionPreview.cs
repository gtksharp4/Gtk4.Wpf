using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.UI.Composition;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Hosting;

/// <summary>
/// Connects the Composition layer to XAML elements. <see cref="GetElementVisual"/> gives the visual of an element:
/// its Opacity, Offset, Scale, RotationAngle, CenterPoint, TransformMatrix and Translation move and fade the
/// element (the transform becomes the element's engine render transform, applied after the element's own
/// <c>RenderTransform</c> if it has one). <c>Offset</c> is the layout position of the element in its parent (kept up to
/// date as GTK places the widgets; what is set on top of it moves the element from there). Layout updates Offset
/// directly, so implicit Offset animations do not run for layout moves, and Offset is not tracked while the element
/// has its own RenderTransform. <c>Size</c> follows the element.
/// <see cref="SetElementChildVisual"/> draws a visual tree over the element.
/// </summary>
public static partial class ElementCompositionPreview
{
	static readonly ConditionalWeakTable<UIElement, ElementState> _states = new ConditionalWeakTable<UIElement, ElementState>();

	sealed class ElementState
	{
		public ElementVisual? Visual;
		public Visual? Child;
		public CompositionHost? Host;
		public ICompositionAnimationBase? ShowAnimation;
		public ICompositionAnimationBase? HideAnimation;
	}

	static ElementState StateOf(UIElement element)
	{
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		return _states.GetOrCreateValue(element);
	}

	/// <summary>The visual of the element; the same one every time.</summary>
	public static Visual GetElementVisual(UIElement element) => ElementVisualOf(element);

	internal static ElementVisual ElementVisualOf(UIElement element)
	{
		var state = StateOf(element);
		state.Visual ??= new ElementVisual(CompositorSource.Shared, element);
		state.Visual.SyncSize();
		return state.Visual;
	}

	public static Visual GetElementChildVisual(UIElement element) => StateOf(element).Child!;

	/// <summary>Draws the visual tree over the element, from the element's top left corner, until it is replaced.</summary>
	public static void SetElementChildVisual(UIElement element, Visual visual)
	{
		var state = StateOf(element);
		state.Child = visual;
		if (state.Host == null)
		{
			if (visual == null)
				return;
			state.Host = new CompositionHost(element.Peer) { OwnerVisual = ElementVisualOf(element) };
		}
		state.Host.SetRoot(visual);
	}

	/// <summary>The animation the element starts when it is shown; stored, nothing plays it.</summary>
	public static void SetImplicitShowAnimation(UIElement element, ICompositionAnimationBase animation) =>
		StateOf(element).ShowAnimation = animation;

	/// <summary>The animation the element starts when it is hidden; stored, nothing plays it.</summary>
	public static void SetImplicitHideAnimation(UIElement element, ICompositionAnimationBase animation) =>
		StateOf(element).HideAnimation = animation;

	/// <summary>Always on: <c>UIElement.Translation</c> works without it.</summary>
	public static void SetIsTranslationEnabled(UIElement element, bool value)
	{
		StateOf(element);
	}

	/// <summary>Writes the visual transform of the element again (its own RenderTransform may have changed).</summary>
	internal static void ReapplyTransform(UIElement element)
	{
		if (_states.TryGetValue(element, out var s))
			s.Visual?.ApplyTransform();
	}

	internal static CompositionHost? HostOf(UIElement element) => _states.TryGetValue(element, out var s) ? s.Host : null;
}

/// <summary>The visual of an element: it writes its transform and opacity to the element's engine peer.</summary>
sealed class ElementVisual : ContainerVisual
{
	readonly UIElement _element;

	/// <summary>The element the visual belongs to (the interaction sources feed on its input).</summary>
	internal UIElement Element => _element;

	public ElementVisual(Compositor compositor, UIElement element) : base(compositor)
	{
		_element = element;
		Define("Translation", Vector3.Zero);
		element.Peer.SizeChanged += (s, e) => SyncSize();
		StartLayoutSync();
	}

	Vector3 _layout;
	bool _layoutKnown;

	/// <summary>Raised with the change of the layout position when GTK moved the element after its first placement.</summary>
	internal event Action<Vector3>? LayoutMoved;
	Vector3 _pendingMove;
	int _steadyCalls;

	/// <summary>
	/// A move is reported once the position held for two syncs: GTK applies a changed transform a frame after it is
	/// set, so the sync sees the element jump and jump back, and those two cancel.
	/// </summary>
	void NoteSteady()
	{
		if (_pendingMove == Vector3.Zero || ++_steadyCalls < 2)
			return;
		var move = _pendingMove;
		_pendingMove = Vector3.Zero;
		_steadyCalls = 0;
		if (move.LengthSquared() >= 0.25f)
			LayoutMoved?.Invoke(move);
	}
	Matrix3x2 _applied = Matrix3x2.Identity;
	bool _ticking;
	int _stableFrames;

	// GTK keeps the frame clock running while a tick callback exists: stop after the position was the same this many
	// frames, and arm again on the next layout pass or size change.
	const int StableFramesToStop = 3;

	/// <summary>
	/// Keeps <c>Offset</c> at the element's layout position in its parent: the layout offset moves the stored value,
	/// and what the user set on top of it (the difference to the layout position) stays. GTK places the widgets (there
	/// is no managed arrange to hook), so a layout pass or size change starts a tick callback that follows the
	/// position until it has been steady for a few frames.
	/// </summary>
	void StartLayoutSync()
	{
		_element.Peer.LayoutUpdated += (s, e) => ArmLayoutSync();
		_element.Peer.SizeChanged += (s, e) => ArmLayoutSync();
		ArmLayoutSync();
	}

	internal void ArmLayoutSync()
	{
		SyncLayout();
		_stableFrames = 0;
		if (_ticking)
			return;
		_ticking = true;
		_element.Peer.Widget.AddTickCallback((w, clock) =>
		{
			_stableFrames = SyncLayout() ? 0 : _stableFrames + 1;
			if (_stableFrames < StableFramesToStop)
				return true;
			_ticking = false;
			return false;
		});
	}

	/// <summary>Moves the stored Offset with the layout position; true when the position changed.</summary>
	internal bool SyncLayout()
	{
		// The element's own RenderTransform is composed into the peer transform: its layout position is not known.
		if (_element.RenderTransform != null)
			return false;
		var widget = _element.Peer.Widget;
		var parent = ((_element as FrameworkElement)?.Parent as FrameworkElement)?.Peer.Widget ?? widget.Parent;
		if (parent == null || !widget.IsMapped || !widget.ComputeBounds(parent, out var bounds))
			return false;
		// The bounds hold the transform of the visual: the layout position is their centre less the transformed
		// centre of the (untransformed) widget.
		var centre = Vector2.Transform(new Vector2(widget.Width / 2f, widget.Height / 2f), _applied);
		var layout = new Vector3(bounds.X + bounds.Width / 2f - centre.X, bounds.Y + bounds.Height / 2f - centre.Y, 0);
		bool known = _layoutKnown;
		_layoutKnown = true;
		if (Math.Abs(layout.X - _layout.X) < 0.01f && Math.Abs(layout.Y - _layout.Y) < 0.01f)
		{
			NoteSteady();
			return false;
		}
		var delta = layout - _layout;
		_layout = layout;
		Assign("Offset", Get<Vector3>("Offset") + delta);
		if (known)
		{
			_pendingMove += delta;
			_steadyCalls = 0;
		}
		return true;
	}

	internal override bool AcceptsRotationAlias => true;

	internal Vector3 Translation
	{
		get => Get<Vector3>("Translation");
		set => Set("Translation", value);
	}

	Vector2 _themeTranslate;
	Vector2 _themeScale = Vector2.One;

	/// <summary>
	/// The motion of the theme animations and transitions: a translation and a scale about the centre of the element,
	/// composed with the visual but kept apart from its Translation, Scale and CenterPoint, which stay the app's.
	/// </summary>
	internal Vector2 ThemeTranslate => _themeTranslate;

	internal Vector2 ThemeScale => _themeScale;

	/// <summary>The layout position last read from GTK.</summary>
	internal Vector3 LayoutPosition => _layout;

	/// <summary>The layout position is known and held for several frames (the layout sync stopped ticking).</summary>
	internal bool IsLayoutSteady => _layoutKnown && !_ticking;

	internal void SetThemeMotion(Vector2 translate, Vector2 scale)
	{
		if (translate == _themeTranslate && scale == _themeScale)
			return;
		_themeTranslate = translate;
		_themeScale = scale;
		ApplyTransform();
	}

	internal void SyncSize()
	{
		var size = new Vector2((float)_element.Peer.ActualWidth, (float)_element.Peer.ActualHeight);
		if (size != Get<Vector2>("Size"))
			Assign("Size", size);
	}

	internal override void OnChanged(string name)
	{
		if (name == "Opacity")
		{
			_element.Peer.Opacity = Get<float>("Opacity");
		}
		else if (name == "Translation")
		{
			ApplyTransform();
			_element.UpdateThemeShadow();
		}
		else if (name == "Offset" || name == "Scale" || name == "RotationAngle"
			|| name == "CenterPoint" || name == "TransformMatrix" || name == "AnchorPoint" || name == "Size")
		{
			ApplyTransform();
		}
	}

	internal void ApplyTransform()
	{
		var offset = Get<Vector3>("Offset") - _layout + Get<Vector3>("Translation");
		var anchor = Get<Vector2>("AnchorPoint");
		var size = Get<Vector2>("Size");
		var center = Get<Vector3>("CenterPoint");
		var scale = Get<Vector3>("Scale");
		var m = Get<Matrix4x4>("TransformMatrix");
		var half = new Vector2((float)_element.Peer.ActualWidth / 2, (float)_element.Peer.ActualHeight / 2);
		var matrix = Matrix3x2.CreateTranslation(-half.X, -half.Y);
		matrix *= Matrix3x2.CreateScale(_themeScale.X, _themeScale.Y);
		matrix *= Matrix3x2.CreateTranslation(half.X + _themeTranslate.X, half.Y + _themeTranslate.Y);
		matrix *= Matrix3x2.CreateTranslation(-center.X, -center.Y);
		matrix *= new Matrix3x2(m.M11, m.M12, m.M21, m.M22, m.M41, m.M42);
		matrix *= Matrix3x2.CreateScale(scale.X, scale.Y);
		matrix *= Matrix3x2.CreateRotation(Get<float>("RotationAngle"));
		matrix *= Matrix3x2.CreateTranslation(center.X, center.Y);
		matrix *= Matrix3x2.CreateTranslation(offset.X - anchor.X * size.X, offset.Y - anchor.Y * size.Y);
		_applied = matrix;
		_element.ApplyCompositionTransform(matrix.IsIdentity ? null
			: new Wpf.Media.MatrixTransform(new Wpf.Media.Matrix(matrix.M11, matrix.M12, matrix.M21, matrix.M22, matrix.M31,
				matrix.M32)));
	}
}

/// <summary>The compositor of the windows: one per process, as the UI has one thread.</summary>
static class CompositorSource
{
	static Compositor? _shared;

	public static Compositor Shared => _shared ??= new Compositor();
}
