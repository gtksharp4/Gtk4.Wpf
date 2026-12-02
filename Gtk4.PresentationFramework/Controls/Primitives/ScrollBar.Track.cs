using System;
using System.Windows.Data;

namespace System.Windows.Controls.Primitives;

/// <summary>
/// Template plumbing of the scroll bar: the <see cref="Track"/> named <c>PART_Track</c> follows the scroll bar's
/// range, and the thumb's drag events (which bubble from the template up to the scroll bar) move the value, as
/// WPF's ScrollBar does.
/// </summary>
/// <remarks>
/// Gaps: WPF's MaxPerpendicularDelta snap-back (a drag 150 px off the bar restores the value from drag start) needs
/// the live mouse position and is not implemented (<c>_previousValue</c> is recorded for it). ScrollBar still derives
/// from Control rather than RangeBase, so its ValueChanged is a plain CLR event and there are no range-base
/// automation peers. The template tree is built but, as the scroll bar is native, not drawn.
/// </remarks>
public partial class ScrollBar
{
	/// <summary>Identifies the bubbling Scroll event.</summary>
	public static readonly RoutedEvent ScrollEvent = EventManager.RegisterRoutedEvent(
		nameof(Scroll), RoutingStrategy.Bubble, typeof(ScrollEventHandler), typeof(ScrollBar));

	/// <summary>The <see cref="Primitives.Track"/> of the current template (<c>PART_Track</c>), or null.</summary>
	public Track? Track { get; private set; }

	/// <inheritdoc/>
	protected override void OnTemplateChanged(ControlTemplate? template)
	{
		if (TemplateRootInternal is { } old && ReferenceEquals(old.LogicalParent, this)) old.LogicalParent = null;
		base.OnTemplateChanged(template);
		Track = GetTemplateChild("PART_Track") as Track;
		if (Track != null)
			BindTrack(Track);
		// The template root hangs below the scroll bar so the thumb's events bubble up to it.
		if (TemplateRootInternal is { } root)
			root.LogicalParent = this;
	}

	void BindTrack(Track track)
	{
		BindTrackProperty(track, Track.MinimumProperty, MinimumProperty);
		BindTrackProperty(track, Track.MaximumProperty, MaximumProperty);
		BindTrackProperty(track, Track.ValueProperty, ValueProperty);
		BindTrackProperty(track, Track.ViewportSizeProperty, ViewportSizeProperty);
		BindTrackProperty(track, Track.OrientationProperty, OrientationProperty);
	}

	// A value the template set on the track itself wins, as in WPF's BindToTemplatedParent.
	void BindTrackProperty(Track track, DependencyProperty trackProperty, DependencyProperty source)
	{
		if (!ReferenceEquals(track.ReadLocalValue(trackProperty), DependencyProperty.UnsetValue)) return;
		track.SetBinding(trackProperty, new Binding
		{
			Source = this,
			Path = new PropertyPath(source),
			Mode = BindingMode.OneWay,
		});
	}

	bool _hasScrolled;
	double _previousValue;

	// The scroll bar is native, so its template root is parented (for event routing) but never drawn: it is held
	// back from Loaded, as an unselected tab's content is, so no Loaded handler or storyboard runs on undrawn elements.
	internal override bool HoldsBackLoaded(UIElement child) =>
		ReferenceEquals(child, TemplateRootInternal) || base.HoldsBackLoaded(child);

	// As in WPF, the handlers only track state and never mark the event handled, so ancestors still see thumb drags.
	void OnThumbDragStarted(DragStartedEventArgs e)
	{
		if (!ThumbIsOfTrack(e)) return;
		_hasScrolled = false;
		_previousValue = Value;
	}

	void OnThumbDragDelta(DragDeltaEventArgs e)
	{
		if (!ThumbIsOfTrack(e) || Track == null) return;
		double delta = Track.ValueFromDistance(e.HorizontalChange, e.VerticalChange);
		if (double.IsNaN(delta) || double.IsInfinity(delta) || Math.Abs(delta) < 1e-10) return;
		double newValue = Math.Max(Minimum, Math.Min(Maximum, Value + delta));
		if (Math.Abs(newValue - Value) < 1e-10) return;
		_hasScrolled = true;
		Value = newValue;
		RaiseScroll(ScrollEventType.ThumbTrack, Value);
	}

	void OnThumbDragCompleted(DragCompletedEventArgs e)
	{
		if (!ThumbIsOfTrack(e) || !_hasScrolled) return;
		_hasScrolled = false;
		RaiseScroll(ScrollEventType.EndScroll, Value);
	}

	bool ThumbIsOfTrack(RoutedEventArgs e) =>
		Track != null && ReferenceEquals(e.OriginalSource, Track.Thumb);

	void RaiseScroll(ScrollEventType type, double newValue) =>
		RaiseEvent(new ScrollEventArgs(type, newValue));

	static void RegisterThumbHandlers()
	{
		EventManager.RegisterClassHandler(typeof(ScrollBar), Thumb.DragStartedEvent,
			new DragStartedEventHandler((s, e) => ((ScrollBar)s).OnThumbDragStarted(e)));
		EventManager.RegisterClassHandler(typeof(ScrollBar), Thumb.DragDeltaEvent,
			new DragDeltaEventHandler((s, e) => ((ScrollBar)s).OnThumbDragDelta(e)));
		EventManager.RegisterClassHandler(typeof(ScrollBar), Thumb.DragCompletedEvent,
			new DragCompletedEventHandler((s, e) => ((ScrollBar)s).OnThumbDragCompleted(e)));
	}
}
