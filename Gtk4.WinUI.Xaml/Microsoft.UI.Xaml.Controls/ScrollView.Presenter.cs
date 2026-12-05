using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public partial class ScrollView
{
	ScrollPresenter? _presenter;
	CompositionPropertySet? _sources;
	Compositor? _sourcesCompositor;

	/// <summary>
	/// The presenter bound to this view: it shares the content, offsets, zoom and events with the view, and takes
	/// the scroll controllers (<see cref="ScrollPresenter.VerticalScrollController"/>) that drive it.
	/// </summary>
	public ScrollPresenter ScrollPresenter
	{
		get
		{
			if (_presenter == null)
			{
				_presenter = new ScrollPresenter(this);
				SetValue(ScrollPresenterProperty, _presenter);
			}
			return _presenter;
		}
	}

	public static DependencyProperty ScrollPresenterProperty { get; } = DependencyProperty.Register(
		nameof(ScrollPresenter), typeof(ScrollPresenter), typeof(ScrollView), new PropertyMetadata(null!));

	/// <summary>
	/// Raised for a ScrollTo or ScrollBy whose options use <see cref="ScrollingAnimationMode.Enabled"/>, with the
	/// start and end positions and a default animation. The view moves at once: replacing the animation has no effect.
	/// </summary>
	public event TypedEventHandler<ScrollView, ScrollingScrollAnimationStartingEventArgs>? ScrollAnimationStarting;

	/// <summary>The zoom counterpart of <see cref="ScrollAnimationStarting"/>.</summary>
	public event TypedEventHandler<ScrollView, ScrollingZoomAnimationStartingEventArgs>? ZoomAnimationStarting;

	/// <summary>
	/// A property set that follows the view, for expression animations: Vector2 values <c>Extent</c>,
	/// <c>Viewport</c>, <c>Offset</c>, <c>Position</c> (both the scroll offsets), <c>MinPosition</c> (zero) and
	/// <c>MaxPosition</c> (the scrollable size), and the scalar <c>ZoomFactor</c>. It is updated whenever the view
	/// changes, and is a plain set: no animation reads it from the render thread.
	/// </summary>
	public CompositionPropertySet ExpressionAnimationSources
	{
		get
		{
			if (_sources == null)
			{
				_sourcesCompositor = new Compositor();
				_sources = _sourcesCompositor.CreatePropertySet();
				ViewChanged += (s, e) => SyncSources();
				ExtentChanged += (s, e) => SyncSources();
				Scroller.ScrollChanged += (s, e) => SyncSources();
				Scroller.SizeChanged += (s, e) => SyncSources();
				ZoomCompleted += (s, e) => SyncSources();
			}
			SyncSources();
			return _sources;
		}
	}

	void SyncSources()
	{
		var set = _sources;
		if (set == null)
			return;
		var offsets = new Vector2((float)HorizontalOffset, (float)VerticalOffset);
		set.InsertVector2("Extent", new Vector2((float)ExtentWidth, (float)ExtentHeight));
		set.InsertVector2("Viewport", new Vector2((float)ViewportWidth, (float)ViewportHeight));
		set.InsertVector2("Offset", offsets);
		set.InsertVector2("Position", offsets);
		set.InsertVector2("MinPosition", Vector2.Zero);
		set.InsertVector2("MaxPosition", new Vector2((float)ScrollableWidth, (float)ScrollableHeight));
		set.InsertScalar("ZoomFactor", ZoomFactor);
	}

	// Raised before the view moves, when the options ask for an animation; the id is the one the call returns.
	void AnnounceScroll(ScrollingScrollOptions options, double horizontal, double vertical)
	{
		if (ScrollAnimationStarting == null || options.AnimationMode != ScrollingAnimationMode.Enabled
			|| !(AllowsHorizontal || AllowsVertical))
			return;
		var start = new Vector2((float)HorizontalOffset, (float)VerticalOffset);
		var end = new Vector2(
			AllowsHorizontal ? (float)Math.Max(0, Math.Min(ScrollableWidth, horizontal)) : start.X,
			AllowsVertical ? (float)Math.Max(0, Math.Min(ScrollableHeight, vertical)) : start.Y);
		var animation = new Compositor().CreateVector3KeyFrameAnimation();
		ScrollAnimationStarting?.Invoke(this,
			new ScrollingScrollAnimationStartingEventArgs(animation, _correlation + 1, start, end));
	}

	void AnnounceZoom(ScrollingZoomOptions options, float factor, Vector2? center)
	{
		float target = (float)Math.Max(MinZoomFactor, Math.Min(MaxZoomFactor, factor));
		if (ZoomAnimationStarting == null || options.AnimationMode != ScrollingAnimationMode.Enabled
			|| target == _zoom)
			return;
		var c = center ?? new Vector2((float)ViewportWidth / 2, (float)ViewportHeight / 2);
		var animation = new Compositor().CreateVector3KeyFrameAnimation();
		ZoomAnimationStarting?.Invoke(this,
			new ScrollingZoomAnimationStartingEventArgs(animation, c, _correlation + 1, _zoom, target));
	}
}
