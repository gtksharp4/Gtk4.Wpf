using System;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public enum ParallaxSourceOffsetKind
{
	Absolute = 0,
	Relative = 1,
}

/// <summary>
/// Moves its <see cref="Child"/> slower than the <see cref="Source"/> (a ScrollViewer, ScrollView, ListView or
/// GridView) scrolls, clipped to the view. Along an axis the effect runs from the source offset where it starts to the
/// one where it ends: with <see cref="ParallaxSourceOffsetKind.Relative"/> these are computed from the position of the
/// view in the source (from the offset at which the view enters the source's viewport to the one at which it has left
/// it) plus the start and end offsets; with Absolute they are the start offset and the end offset (an end offset of 0
/// means the end of the scrollable range). Over that range the child moves, opposite to the scroll direction, up to
/// the Shift (so a positive shift moves the child up when scrolling down); the shift is limited to the child's excess
/// size when <see cref="IsVerticalShiftClamped"/> / <see cref="IsHorizontalShiftClamped"/> and to the Max...ShiftRatio
/// times the distance the source scrolled over the range. A shift of 0 does not move the child.
/// </summary>
[Markup.ContentProperty(Name = "Child")]
public class ParallaxView : FrameworkElement
{
	WpfC.ScrollViewer? _scroller;

	public ParallaxView()
	{
		var host = (HostedPanel)Peer;
		host.ClipToBounds = true;
		host.Measurer = MeasureLayout;
		host.Arranger = ArrangeLayout;
	}

	public static DependencyProperty ChildProperty { get; } = DependencyProperty.Register(
		nameof(Child), typeof(UIElement), typeof(ParallaxView), new PropertyMetadata(null!, OnChildChanged));

	public static DependencyProperty HorizontalShiftProperty { get; } = Register(nameof(HorizontalShift), typeof(double), 0.0);

	public static DependencyProperty HorizontalSourceEndOffsetProperty { get; } = Register(
		nameof(HorizontalSourceEndOffset), typeof(double), 0.0);

	public static DependencyProperty HorizontalSourceOffsetKindProperty { get; } = Register(
		nameof(HorizontalSourceOffsetKind), typeof(ParallaxSourceOffsetKind), ParallaxSourceOffsetKind.Relative);

	public static DependencyProperty HorizontalSourceStartOffsetProperty { get; } = Register(
		nameof(HorizontalSourceStartOffset), typeof(double), 0.0);

	public static DependencyProperty IsHorizontalShiftClampedProperty { get; } = Register(
		nameof(IsHorizontalShiftClamped), typeof(bool), true);

	public static DependencyProperty IsVerticalShiftClampedProperty { get; } = Register(
		nameof(IsVerticalShiftClamped), typeof(bool), true);

	public static DependencyProperty MaxHorizontalShiftRatioProperty { get; } = Register(
		nameof(MaxHorizontalShiftRatio), typeof(double), 1.0);

	public static DependencyProperty MaxVerticalShiftRatioProperty { get; } = Register(
		nameof(MaxVerticalShiftRatio), typeof(double), 1.0);

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(UIElement), typeof(ParallaxView), new PropertyMetadata(null!, OnSourceChanged));

	public static DependencyProperty VerticalShiftProperty { get; } = Register(nameof(VerticalShift), typeof(double), 0.0);

	public static DependencyProperty VerticalSourceEndOffsetProperty { get; } = Register(
		nameof(VerticalSourceEndOffset), typeof(double), 0.0);

	public static DependencyProperty VerticalSourceOffsetKindProperty { get; } = Register(
		nameof(VerticalSourceOffsetKind), typeof(ParallaxSourceOffsetKind), ParallaxSourceOffsetKind.Relative);

	public static DependencyProperty VerticalSourceStartOffsetProperty { get; } = Register(
		nameof(VerticalSourceStartOffset), typeof(double), 0.0);

	public UIElement Child
	{
		get => (UIElement)GetValue(ChildProperty);
		set => SetValue(ChildProperty, value);
	}

	public double HorizontalShift
	{
		get => (double)GetValue(HorizontalShiftProperty);
		set => SetValue(HorizontalShiftProperty, value);
	}

	public double HorizontalSourceEndOffset
	{
		get => (double)GetValue(HorizontalSourceEndOffsetProperty);
		set => SetValue(HorizontalSourceEndOffsetProperty, value);
	}

	public ParallaxSourceOffsetKind HorizontalSourceOffsetKind
	{
		get => (ParallaxSourceOffsetKind)GetValue(HorizontalSourceOffsetKindProperty);
		set => SetValue(HorizontalSourceOffsetKindProperty, value);
	}

	public double HorizontalSourceStartOffset
	{
		get => (double)GetValue(HorizontalSourceStartOffsetProperty);
		set => SetValue(HorizontalSourceStartOffsetProperty, value);
	}

	public bool IsHorizontalShiftClamped
	{
		get => (bool)GetValue(IsHorizontalShiftClampedProperty);
		set => SetValue(IsHorizontalShiftClampedProperty, value);
	}

	public bool IsVerticalShiftClamped
	{
		get => (bool)GetValue(IsVerticalShiftClampedProperty);
		set => SetValue(IsVerticalShiftClampedProperty, value);
	}

	public double MaxHorizontalShiftRatio
	{
		get => (double)GetValue(MaxHorizontalShiftRatioProperty);
		set => SetValue(MaxHorizontalShiftRatioProperty, value);
	}

	public double MaxVerticalShiftRatio
	{
		get => (double)GetValue(MaxVerticalShiftRatioProperty);
		set => SetValue(MaxVerticalShiftRatioProperty, value);
	}

	public UIElement Source
	{
		get => (UIElement)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	public double VerticalShift
	{
		get => (double)GetValue(VerticalShiftProperty);
		set => SetValue(VerticalShiftProperty, value);
	}

	public double VerticalSourceEndOffset
	{
		get => (double)GetValue(VerticalSourceEndOffsetProperty);
		set => SetValue(VerticalSourceEndOffsetProperty, value);
	}

	public ParallaxSourceOffsetKind VerticalSourceOffsetKind
	{
		get => (ParallaxSourceOffsetKind)GetValue(VerticalSourceOffsetKindProperty);
		set => SetValue(VerticalSourceOffsetKindProperty, value);
	}

	public double VerticalSourceStartOffset
	{
		get => (double)GetValue(VerticalSourceStartOffsetProperty);
		set => SetValue(VerticalSourceStartOffsetProperty, value);
	}

	/// <summary>Computes the automatic offsets again; the offsets are always computed from the current layout.</summary>
	public void RefreshAutomaticHorizontalOffsets() => Invalidate();

	/// <summary>Computes the automatic offsets again; the offsets are always computed from the current layout.</summary>
	public void RefreshAutomaticVerticalOffsets() => Invalidate();

	internal override Wpf.FrameworkElement CreatePeer() => new HostedPanel();

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren
	{
		get
		{
			if (Child != null)
				yield return Child;
		}
	}

	static DependencyProperty Register(string name, Type type, object defaultValue) =>
		DependencyProperty.Register(name, type, typeof(ParallaxView), new PropertyMetadata(defaultValue, OnChanged));

	static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ParallaxView)d).Invalidate();

	void Invalidate() => ((HostedPanel)Peer).InvalidateHost();

	static void OnChildChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var view = (ParallaxView)d;
		var panel = (WpfC.Panel)view.Peer;
		if (e.OldValue is UIElement old)
		{
			panel.Children.Remove(old.Peer);
			(old as FrameworkElement)?.SetParentCore(null);
		}
		if (e.NewValue is UIElement child)
		{
			Microsoft.UI.Xaml.Media.Animation.ThemeTransitionPlayer.FlushGhost(child);
			panel.Children.Add(child.Peer);
			(child as FrameworkElement)?.SetParentCore(view);
		}
		view.Invalidate();
	}

	static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var view = (ParallaxView)d;
		if (view._scroller != null)
			view._scroller.ScrollChanged -= view.OnScrolled;
		view._scroller = (e.NewValue as UIElement)?.Peer as WpfC.ScrollViewer;
		if (view._scroller != null)
			view._scroller.ScrollChanged += view.OnScrolled;
		view.Invalidate();
	}

	void OnScrolled(object? sender, WpfC.ScrollChangedEventArgs e)
	{
		// The routed event bubbles from nested scrollers.
		if (ReferenceEquals(e.OriginalSource, _scroller))
			Invalidate();
	}

	Wpf.Size MeasureLayout(Wpf.Size available)
	{
		var child = Child;
		if (child == null)
			return default;
		child.Measure(new Size(available.Width, available.Height));
		return new Wpf.Size(child.DesiredSize.Width, child.DesiredSize.Height);
	}

	Wpf.Size ArrangeLayout(Wpf.Size final)
	{
		var child = Child;
		if (child == null)
			return final;
		var desired = child.DesiredSize;
		double width = Math.Max(final.Width, desired.Width), height = Math.Max(final.Height, desired.Height);
		child.Arrange(new Rect(
			-Offset(true, width - final.Width), -Offset(false, height - final.Height), width, height));
		return final;
	}

	// How far the child has moved (towards the start of the view) along one axis, in 0 .. excess.
	double Offset(bool horizontal, double excess)
	{
		var scroller = _scroller;
		double shift = horizontal ? HorizontalShift : VerticalShift;
		if (scroller == null || shift == 0)
			return 0;
		double offset = horizontal ? scroller.HorizontalOffset : scroller.VerticalOffset;
		double scrollable = horizontal ? scroller.ScrollableWidth : scroller.ScrollableHeight;
		double viewport = horizontal ? scroller.ViewportWidth : scroller.ViewportHeight;
		var kind = horizontal ? HorizontalSourceOffsetKind : VerticalSourceOffsetKind;
		double startOffset = horizontal ? HorizontalSourceStartOffset : VerticalSourceStartOffset;
		double endOffset = horizontal ? HorizontalSourceEndOffset : VerticalSourceEndOffset;
		double start, end;
		if (kind == ParallaxSourceOffsetKind.Absolute)
		{
			start = startOffset;
			end = endOffset > 0 ? endOffset : scrollable;
		}
		else
		{
			double position = 0, length = horizontal ? ActualWidth : ActualHeight;
			if (Peer.IsLoaded && scroller.IsLoaded
				&& Peer.Widget.ComputeBounds(scroller.Widget, out var bounds))
				position = (horizontal ? bounds.X : bounds.Y) + offset;
			start = Math.Max(0, position - viewport) + startOffset;
			end = Math.Min(scrollable, position + length) + endOffset;
		}
		if (end <= start)
			return 0;
		double progress = Math.Max(0, Math.Min(1, (offset - start) / (end - start)));
		double ratio = horizontal ? MaxHorizontalShiftRatio : MaxVerticalShiftRatio;
		double limit = ratio * (end - start);
		double moved = Math.Sign(shift) * Math.Min(Math.Abs(shift), limit);
		if (horizontal ? IsHorizontalShiftClamped : IsVerticalShiftClamped)
			moved = Math.Sign(moved) * Math.Min(Math.Abs(moved), Math.Max(0, excess));
		return moved * progress;
	}
}
