using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.UI.Composition;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Hosting;

/// <summary>
/// Connects the Composition layer to XAML elements. <see cref="GetElementVisual"/> gives the visual of an element:
/// its Opacity, Offset, Scale, RotationAngle, CenterPoint, TransformMatrix and Translation move and fade the
/// element (the transform becomes the element's engine render transform, unless the element sets its own
/// <c>RenderTransform</c>). Fallback: <c>Offset</c> starts at zero and is a delta from the layout position (layout
/// does not write it, so implicit Offset animations do not follow layout changes); <c>Size</c> follows the element.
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
			state.Host = new CompositionHost(element.Peer);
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

	public ElementVisual(Compositor compositor, UIElement element) : base(compositor)
	{
		_element = element;
		Define("Translation", Vector3.Zero);
		element.Peer.SizeChanged += (s, e) => SyncSize();
	}

	internal override bool AcceptsRotationAlias => true;

	internal Vector3 Translation
	{
		get => Get<Vector3>("Translation");
		set => Set("Translation", value);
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
		else if (name == "Offset" || name == "Translation" || name == "Scale" || name == "RotationAngle"
			|| name == "CenterPoint" || name == "TransformMatrix" || name == "AnchorPoint" || name == "Size")
		{
			ApplyTransform();
		}
	}

	internal void ApplyTransform()
	{
		// An element with a RenderTransform of its own keeps it.
		if (_element.RenderTransform != null)
			return;
		var offset = Get<Vector3>("Offset") + Get<Vector3>("Translation");
		var anchor = Get<Vector2>("AnchorPoint");
		var size = Get<Vector2>("Size");
		var center = Get<Vector3>("CenterPoint");
		var scale = Get<Vector3>("Scale");
		var m = Get<Matrix4x4>("TransformMatrix");
		var matrix = Matrix3x2.CreateTranslation(-center.X, -center.Y);
		matrix *= new Matrix3x2(m.M11, m.M12, m.M21, m.M22, m.M41, m.M42);
		matrix *= Matrix3x2.CreateScale(scale.X, scale.Y);
		matrix *= Matrix3x2.CreateRotation(Get<float>("RotationAngle"));
		matrix *= Matrix3x2.CreateTranslation(center.X, center.Y);
		matrix *= Matrix3x2.CreateTranslation(offset.X - anchor.X * size.X, offset.Y - anchor.Y * size.Y);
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
