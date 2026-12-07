using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The read-only dependency properties the engine computes (FocusState, PointerCaptures), the clip, the actual
/// offset and rasterization scale, and the direct-manipulation members.
/// </summary>
public partial class UIElement
{
	FocusState _notifiedFocusState;
	int _notifiedCaptures;
	bool _focusStateWatched;
	bool _capturesWatched;
	RectangleGeometry? _clip;

	public static DependencyProperty FocusStateProperty { get; } = DependencyProperty.Register(
		nameof(FocusState), typeof(FocusState), typeof(UIElement), new PropertyMetadata(FocusState.Unfocused));

	public static DependencyProperty PointerCapturesProperty { get; } = DependencyProperty.Register(
		nameof(PointerCaptures), typeof(IReadOnlyList<Pointer>), typeof(UIElement), new PropertyMetadata(null!));

	public static DependencyProperty ClipProperty { get; } = DependencyProperty.Register(
		nameof(Clip), typeof(RectangleGeometry), typeof(UIElement),
		new PropertyMetadata(null!, (d, e) => ((UIElement)d).ApplyClip((RectangleGeometry?)e.NewValue)));

	public static DependencyProperty CanBeScrollAnchorProperty { get; } = DependencyProperty.Register(
		nameof(CanBeScrollAnchor), typeof(bool), typeof(UIElement), new PropertyMetadata(false));

	public static DependencyProperty UseSystemFocusVisualsProperty { get; } = DependencyProperty.Register(
		nameof(UseSystemFocusVisuals), typeof(bool), typeof(UIElement), new PropertyMetadata(false));

	public static RoutedEvent ManipulationStartingEvent { get; } = new RoutedEvent(
		"ManipulationStarting", typeof(ManipulationStartingEventHandler),
		(e, d) => e.ManipulationStarting += (ManipulationStartingEventHandler)d,
		(e, d) => e.ManipulationStarting -= (ManipulationStartingEventHandler)d);

	/// <summary>
	/// A rectangle outside which the element and its content are not drawn (and do not take pointer input), in the
	/// element's own coordinates. Changing <see cref="RectangleGeometry.Rect"/> of the assigned geometry moves the clip.
	/// </summary>
	public RectangleGeometry Clip
	{
		get => (RectangleGeometry)GetValue(ClipProperty);
		set => SetValue(ClipProperty, value);
	}

	/// <summary>
	/// Whether the element may be chosen as the scroll anchor of a scroller. Stored: the layer's scroll viewer keeps
	/// its offset and does not re-anchor on a layout change, so the flag changes nothing.
	/// </summary>
	public bool CanBeScrollAnchor
	{
		get => (bool)GetValue(CanBeScrollAnchorProperty);
		set => SetValue(CanBeScrollAnchorProperty, value);
	}

	/// <summary>
	/// Whether the element uses the system focus rectangle instead of a template's own focus visuals. Stored and
	/// bindable like WinUI's; the GTK engine draws its own focus ring either way.
	/// </summary>
	public bool UseSystemFocusVisuals
	{
		get => (bool)GetValue(UseSystemFocusVisualsProperty);
		set => SetValue(UseSystemFocusVisualsProperty, value);
	}

	/// <summary>The offset of the element from its parent, as the last layout pass placed it (z is 0).</summary>
	public Vector3 ActualOffset
	{
		get
		{
			if (VisualTreeHelper.GetParent(this) is not UIElement parent)
				return Vector3.Zero;
			var origin = Peer.TranslatePoint(new Wpf.Point(0, 0), parent.Peer);
			return new Vector3((float)origin.X, (float)origin.Y, 0);
		}
	}

	/// <summary>The scale of the display the element is on (1 while it is in no window).</summary>
	public double RasterizationScale => XamlRoot?.RasterizationScale ?? 1.0;

	/// <summary>
	/// Direct manipulation (touch panning on the compositor thread) does not exist on the GTK engine: nothing starts,
	/// so this is false. The manipulation events of the element still work from pointer input.
	/// </summary>
	public static bool TryStartDirectManipulation(Pointer value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		return false;
	}

	/// <summary>No direct manipulation is ever active (see <see cref="TryStartDirectManipulation"/>): false.</summary>
	public bool CancelDirectManipulations() => false;

	/// <summary>
	/// Accepted and ignored: a scroll port is told about direct manipulations, which the layer does not start.
	/// </summary>
	public static void RegisterAsScrollPort(UIElement element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
	}

	/// <summary>
	/// Describes a property of the element's composition visual (Offset, Opacity, Translation...) to a
	/// composition animation, as the visual from <c>ElementCompositionPreview.GetElementVisual</c> would.
	/// </summary>
	public void PopulatePropertyInfo(string propertyName, global::Microsoft.UI.Composition.AnimationPropertyInfo propertyInfo) =>
		Hosting.ElementCompositionPreview.ElementVisualOf(this).PopulatePropertyInfo(propertyName, propertyInfo);

	internal override bool TryGetComputed(DependencyProperty dp, out object? value)
	{
		if (dp == FocusStateProperty)
			value = FocusState;
		else if (dp == PointerCapturesProperty)
			value = PointerCaptures;
		else
		{
			value = null;
			return false;
		}
		return true;
	}

	internal override void OnWatchRegistered(DependencyProperty dp)
	{
		if (dp == FocusStateProperty && !_focusStateWatched)
		{
			_focusStateWatched = true;
			_notifiedFocusState = FocusState;
			Hook(InputHook.Focus);
		}
		else if (dp == PointerCapturesProperty && !_capturesWatched)
		{
			_capturesWatched = true;
			_notifiedCaptures = Peer.IsMouseCaptured ? 1 : 0;
			Peer.GotMouseCapture += (s, e) => NotifyCapturesChanged();
			Peer.LostMouseCapture += (s, e) => NotifyCapturesChanged();
		}
	}

	void NotifyFocusStateChanged()
	{
		if (!_focusStateWatched)
			return;
		var now = FocusState;
		if (now == _notifiedFocusState)
			return;
		var old = _notifiedFocusState;
		_notifiedFocusState = now;
		RaiseComputedChanged(FocusStateProperty, old, now);
	}

	void NotifyCapturesChanged()
	{
		int now = Peer.IsMouseCaptured ? 1 : 0;
		if (now == _notifiedCaptures)
			return;
		_notifiedCaptures = now;
		RaiseComputedChanged(PointerCapturesProperty, null, PointerCaptures);
	}

	void ApplyClip(RectangleGeometry? geometry)
	{
		if (_clip != null)
			_clip.UnregisterPropertyChangedCallback(RectangleGeometry.RectProperty, _clipToken);
		_clip = geometry;
		if (geometry == null)
		{
			Peer.Clip = null;
			return;
		}
		_clipToken = geometry.RegisterPropertyChangedCallback(
			RectangleGeometry.RectProperty, (s, p) => Peer.Clip = geometry.CreatePeerGeometry());
		Peer.Clip = geometry.CreatePeerGeometry();
	}

	long _clipToken;
}
