using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Hosting;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Composition.Interactions;

/// <summary>
/// Feeds the <see cref="InteractionTracker"/>s it was added to from the pointer input of a visual that belongs to an
/// element (<c>ElementCompositionPreview.GetElementVisual</c>); a source of any other visual receives no input.
/// <list type="bullet">
/// <item>Panning: the application calls <see cref="TryRedirectForManipulation"/> with the point of its PointerPressed
/// handler; the drag that follows (left button) moves the tracker's position opposite to the pointer, and inertia
/// continues it from the speed of the last 100 ms when the button is released.</item>
/// <item>The pointer wheel, when <see cref="ManipulationRedirectionMode"/> includes the wheel: the wheel scrolls Y
/// (X with Shift, scale with Ctrl) through <see cref="PointerWheelConfig"/>; a notch carries inertia 48 pixels (the
/// scale changes by 0.1 per notch about the pointer, without inertia). Touchpad scrolling arrives as wheel input and
/// is not told apart from a wheel.</item>
/// <item>Pinch: the engine delivers no pinch, so the scale only changes by Ctrl and the wheel.</item>
/// </list>
/// The defaults the metadata does not give: <see cref="ManipulationRedirectionMode"/> is CapableTouchpadOnly (the
/// wheel is ignored until it is set to PointerWheelOnly or both), the source modes are disabled, the chaining modes
/// are Auto, the rails are off and every axis of the wheel configuration is enabled.
/// </summary>
public class VisualInteractionSource : CompositionObject, ICompositionInteractionSource
{
	/// <summary>How far a wheel notch carries the position, in pixels.</summary>
	const float PixelsPerNotch = 48f;

	const float ScalePerNotch = 0.1f;

	/// <summary>How far (in pixels, per axis) a redirected mouse press must move before the drag starts.</summary>
	const double DragThreshold = 4;

	/// <summary>The input the velocity at the end of a drag is taken from.</summary>
	static readonly TimeSpan VelocityWindow = TimeSpan.FromMilliseconds(100);

	static readonly global::System.Diagnostics.Stopwatch _clock = global::System.Diagnostics.Stopwatch.StartNew();

	/// <summary>The time of the input samples; tests replace it.</summary>
	internal static Func<TimeSpan> TimeSource = () => _clock.Elapsed;

	/// <summary>The modifier keys of the wheel input; tests replace it.</summary>
	internal static Func<WpfInput.ModifierKeys> ModifierSource = () => WpfInput.Keyboard.Modifiers;

	readonly List<InteractionTracker> _trackers = new List<InteractionTracker>();
	readonly InteractionSourceConfiguration _wheel;
	readonly List<(TimeSpan Time, Vector2 Delta)> _samples = new List<(TimeSpan, Vector2)>();
	Xaml.UIElement? _element;
	bool _hooked;
	bool _redirected;
	bool _armed;
	Wpf.Point _press;
	Wpf.Point _last;
	Vector2 _travel;
	List<CompositionConditionalValue> _deltaX = new List<CompositionConditionalValue>();
	List<CompositionConditionalValue> _deltaY = new List<CompositionConditionalValue>();
	List<CompositionConditionalValue> _deltaScale = new List<CompositionConditionalValue>();
	List<CompositionConditionalValue> _centerX = new List<CompositionConditionalValue>();
	List<CompositionConditionalValue> _centerY = new List<CompositionConditionalValue>();

	internal VisualInteractionSource(Compositor compositor, Visual source) : base(compositor)
	{
		Source = source;
		_wheel = new InteractionSourceConfiguration(compositor);
		Define("Position", Vector3.Zero);
		Define("PositionVelocity", Vector3.Zero);
		Define("DeltaPosition", Vector3.Zero);
		Define("Scale", 1f);
		Define("ScaleVelocity", 0f);
		Define("DeltaScale", 0f);
		_element = (source as ElementVisual)?.Element;
	}

	public static VisualInteractionSource Create(Visual source)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		return new VisualInteractionSource(source.Compositor, source);
	}

	/// <summary>
	/// An interaction source for the visual of an element (any <see cref="IVisualElement"/> of the layer, the XAML
	/// elements); throws <see cref="ArgumentException"/> for an object that cannot give its visual.
	/// </summary>
	public static VisualInteractionSource CreateFromIVisualElement(IVisualElement source)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		if (source is not IVisualElement2 withVisual)
			throw new ArgumentException("The element cannot give its visual.", nameof(source));
		return Create(withVisual.GetVisualInternal());
	}

	/// <summary>The change of the scale by the last input (before the modifiers).</summary>
	public float DeltaScale => Get<float>("DeltaScale");

	/// <summary>The change of the position by the last input (before the modifiers).</summary>
	public Vector3 DeltaPosition => Get<Vector3>("DeltaPosition");

	public bool IsPositionXRailsEnabled { get; set; }

	public bool IsPositionYRailsEnabled { get; set; }

	public VisualInteractionSourceRedirectionMode ManipulationRedirectionMode { get; set; } =
		VisualInteractionSourceRedirectionMode.CapableTouchpadOnly;

	/// <summary>Which axes the pointer wheel moves (a wheel notch moves Y, with Shift X, with Ctrl the scale).</summary>
	public InteractionSourceConfiguration PointerWheelConfig => _wheel;

	/// <summary>The sum of the position changes of the current interaction.</summary>
	public Vector3 Position => Get<Vector3>("Position");

	public Vector3 PositionVelocity => Get<Vector3>("PositionVelocity");

	public InteractionChainingMode PositionXChainingMode { get; set; }

	public InteractionSourceMode PositionXSourceMode { get; set; }

	public InteractionChainingMode PositionYChainingMode { get; set; }

	public InteractionSourceMode PositionYSourceMode { get; set; }

	public float Scale => Get<float>("Scale");

	public InteractionChainingMode ScaleChainingMode { get; set; }

	public InteractionSourceMode ScaleSourceMode { get; set; }

	public float ScaleVelocity => Get<float>("ScaleVelocity");

	public Visual Source { get; }

	/// <summary>Changes the X delta of an input: the first conditional value whose condition holds gives the new delta.</summary>
	public void ConfigureDeltaPositionXModifiers(IEnumerable<CompositionConditionalValue> conditionalValues) =>
		_deltaX = Copy(conditionalValues);

	public void ConfigureDeltaPositionYModifiers(IEnumerable<CompositionConditionalValue> conditionalValues) =>
		_deltaY = Copy(conditionalValues);

	public void ConfigureDeltaScaleModifiers(IEnumerable<CompositionConditionalValue> conditionalValues) =>
		_deltaScale = Copy(conditionalValues);

	/// <summary>The X of the point a scale input is about, in content coordinates at scale 1.</summary>
	public void ConfigureCenterPointXModifiers(IEnumerable<CompositionConditionalValue> conditionalValues) =>
		_centerX = Copy(conditionalValues);

	public void ConfigureCenterPointYModifiers(IEnumerable<CompositionConditionalValue> conditionalValues) =>
		_centerY = Copy(conditionalValues);

	static List<CompositionConditionalValue> Copy(IEnumerable<CompositionConditionalValue> values)
	{
		var list = new List<CompositionConditionalValue>();
		if (values != null)
			foreach (var value in values)
				if (value != null)
					list.Add(value);
		return list;
	}

	/// <summary>
	/// Starts moving the trackers with the pointer: call it from a PointerPressed handler of the source's element.
	/// Real WinUI redirects touch only; the engine has no touch, so the left mouse button is redirected here. The
	/// trackers start interacting (and the element captures the mouse) once the pointer has moved 4 px, so a plain click
	/// is left to the children; it does nothing when every source mode is disabled or no tracker uses the source. The
	/// drag lasts until the button is released.
	/// </summary>
	public void TryRedirectForManipulation(PointerPoint pointerPoint)
	{
		if (pointerPoint == null)
			throw new ArgumentNullException(nameof(pointerPoint));
		if (_trackers.Count == 0 || _element == null || _redirected || _armed)
			return;
		if (PositionXSourceMode == InteractionSourceMode.Disabled && PositionYSourceMode == InteractionSourceMode.Disabled
			&& ScaleSourceMode == InteractionSourceMode.Disabled)
			return;
		_armed = true;
		_last = new Wpf.Point(pointerPoint.Position.X, pointerPoint.Position.Y);
		_press = _last;
	}

	/// <summary>The drag moved past the threshold: the trackers start interacting and the element takes the mouse.</summary>
	void Engage()
	{
		_armed = false;
		_redirected = true;
		_travel = Vector2.Zero;
		_samples.Clear();
		Assign("Position", Vector3.Zero);
		foreach (var tracker in _trackers.ToArray())
			tracker.BeginInteraction();
		_element!.Peer.CaptureMouse();
	}

	// ---- the trackers ----------------------------------------------------------------------------------------

	internal void Attach(InteractionTracker tracker)
	{
		if (!_trackers.Contains(tracker))
			_trackers.Add(tracker);
		Hook();
	}

	internal void Detach(InteractionTracker tracker)
	{
		if (!_trackers.Remove(tracker))
			return;
		if (_redirected)
			tracker.EndInteraction(Vector3.Zero, 0, Vector3.Zero);
		if (_trackers.Count == 0)
		{
			_armed = false;
			if (_redirected)
				EndDrag();
		}
	}

	void Hook()
	{
		if (_hooked || _element == null)
			return;
		_hooked = true;
		var peer = _element.Peer;
		peer.MouseWheel += OnWheel;
		peer.AddHandler(Wpf.UIElement.MouseMoveEvent, new WpfInput.MouseEventHandler(OnMove), true);
		peer.AddHandler(Wpf.UIElement.MouseLeftButtonUpEvent, new WpfInput.MouseButtonEventHandler(OnUp), true);
		peer.AddHandler(Wpf.UIElement.LostMouseCaptureEvent, new WpfInput.MouseEventHandler(OnCaptureLost), true);
	}

	// ---- panning ---------------------------------------------------------------------------------------------

	void OnMove(object sender, WpfInput.MouseEventArgs e)
	{
		if (!_redirected && !_armed)
			return;
		if (e.LeftButton != WpfInput.MouseButtonState.Pressed)
		{
			if (_redirected)
				EndDrag();
			_armed = false;
			return;
		}
		var point = e.GetPosition(_element!.Peer);
		if (_armed)
		{
			if (Math.Abs(point.X - _press.X) < DragThreshold && Math.Abs(point.Y - _press.Y) < DragThreshold)
				return;
			Engage();
		}
		var raw = new Vector2((float)(_last.X - point.X), (float)(_last.Y - point.Y));
		_last = point;
		if (raw == Vector2.Zero)
			return;
		_travel += new Vector2(Math.Abs(raw.X), Math.Abs(raw.Y));
		var delta = raw;
		bool xDominant = _travel.X >= _travel.Y;
		if (IsPositionXRailsEnabled && !xDominant)
			delta.X = 0;
		if (IsPositionYRailsEnabled && xDominant)
			delta.Y = 0;
		Assign("DeltaPosition", new Vector3(delta, 0));
		if (PositionXSourceMode == InteractionSourceMode.Disabled)
			delta.X = 0;
		else if (CompositionConditionalValue.TryChoose(_deltaX, this, out float dx))
			delta.X = dx;
		if (PositionYSourceMode == InteractionSourceMode.Disabled)
			delta.Y = 0;
		else if (CompositionConditionalValue.TryChoose(_deltaY, this, out float dy))
			delta.Y = dy;
		Assign("Position", Position + new Vector3(delta, 0));
		_samples.Add((TimeSource(), delta));
		foreach (var tracker in _trackers.ToArray())
			tracker.Interact(new Vector3(delta, 0), 0, Vector3.Zero);
	}

	void OnUp(object sender, WpfInput.MouseButtonEventArgs e)
	{
		_armed = false;
		if (_redirected)
			EndDrag();
	}

	void OnCaptureLost(object sender, WpfInput.MouseEventArgs e)
	{
		_armed = false;
		if (_redirected)
			EndDrag();
	}

	void EndDrag()
	{
		_redirected = false;
		var now = TimeSource();
		var velocity = Vector2.Zero;
		_samples.RemoveAll(s => now - s.Time > VelocityWindow);
		if (_samples.Count > 0)
		{
			var sum = Vector2.Zero;
			foreach (var sample in _samples)
				sum += sample.Delta;
			double seconds = Math.Max(0.016, (now - _samples[0].Time).TotalSeconds);
			velocity = sum / (float)seconds;
		}
		_samples.Clear();
		if (PositionXSourceMode != InteractionSourceMode.EnabledWithInertia)
			velocity.X = 0;
		if (PositionYSourceMode != InteractionSourceMode.EnabledWithInertia)
			velocity.Y = 0;
		Assign("PositionVelocity", new Vector3(velocity, 0));
		_element?.Peer.ReleaseMouseCapture();
		foreach (var tracker in _trackers.ToArray())
			tracker.EndInteraction(new Vector3(velocity, 0), 0, Vector3.Zero);
	}

	// ---- the wheel -------------------------------------------------------------------------------------------

	void OnWheel(object sender, WpfInput.MouseWheelEventArgs e)
	{
		if (_trackers.Count == 0 || e.Handled)
			return;
		var mode = ManipulationRedirectionMode;
		if (mode != VisualInteractionSourceRedirectionMode.PointerWheelOnly
			&& mode != VisualInteractionSourceRedirectionMode.CapableTouchpadAndPointerWheel)
			return;
		var modifiers = ModifierSource();
		int axis = (modifiers & WpfInput.ModifierKeys.Control) != 0 ? 2 : (modifiers & WpfInput.ModifierKeys.Shift) != 0 ? 0 : 1;
		var sourceMode = axis == 0 ? PositionXSourceMode : axis == 1 ? PositionYSourceMode : ScaleSourceMode;
		var configured = axis == 0 ? _wheel.PositionXSourceMode : axis == 1 ? _wheel.PositionYSourceMode
			: _wheel.ScaleSourceMode;
		if (sourceMode == InteractionSourceMode.Disabled || configured == InteractionSourceRedirectionMode.Disabled)
			return;
		float notches = e.Delta / 120f;
		float direction = axis == 2 ? notches : -notches;
		var chaining = axis == 0 ? PositionXChainingMode : axis == 1 ? PositionYChainingMode : ScaleChainingMode;
		bool moves = false;
		foreach (var tracker in _trackers.ToArray())
			moves |= tracker.CanMove(axis, direction);
		if (!moves)
		{
			if (chaining != InteractionChainingMode.Never)
				return;
			e.Handled = true;
			return;
		}
		if (chaining != InteractionChainingMode.Always)
			e.Handled = true;
		bool inertia = sourceMode == InteractionSourceMode.EnabledWithInertia;
		foreach (var tracker in _trackers.ToArray())
		{
			if (axis == 2)
				Zoom(tracker, notches, e);
			else if (inertia)
				tracker.Impulse(axis == 0 ? -notches * PixelsPerNotch : 0, axis == 1 ? -notches * PixelsPerNotch : 0);
			else
				Step(tracker, axis, -notches * PixelsPerNotch);
		}
	}

	static void Step(InteractionTracker tracker, int axis, float distance)
	{
		if (tracker.IsInteracting)
			return;
		tracker.BeginInteraction();
		tracker.Interact(new Vector3(axis == 0 ? distance : 0, axis == 1 ? distance : 0, 0), 0, Vector3.Zero);
		tracker.EndInteraction(Vector3.Zero, 0, Vector3.Zero);
	}

	void Zoom(InteractionTracker tracker, float notches, WpfInput.MouseWheelEventArgs e)
	{
		if (tracker.IsInteracting)
			return;
		Wpf.Point point;
		try
		{
			point = e.GetPosition(_element!.Peer);
		}
		catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
		{
			point = default;
		}
		var center = (tracker.Position + new Vector3((float)point.X, (float)point.Y, 0)) / tracker.Scale;
		float delta = notches * ScalePerNotch;
		Assign("DeltaScale", delta);
		if (CompositionConditionalValue.TryChoose(_deltaScale, this, out float modified))
			delta = modified;
		if (CompositionConditionalValue.TryChoose(_centerX, this, out float cx))
			center.X = cx;
		if (CompositionConditionalValue.TryChoose(_centerY, this, out float cy))
			center.Y = cy;
		tracker.BeginInteraction();
		tracker.Interact(Vector3.Zero, delta, center);
		Assign("Scale", tracker.Scale);
		tracker.EndInteraction(Vector3.Zero, 0, center);
	}
}
