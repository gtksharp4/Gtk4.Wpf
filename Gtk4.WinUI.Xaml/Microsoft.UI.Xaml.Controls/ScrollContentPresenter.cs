using System.Collections.Generic;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The content presenter of a scroll host: it shows its content in a viewport and scrolls it along the axes
/// <see cref="CanHorizontallyScroll"/> and <see cref="CanVerticallyScroll"/> allow (neither by default, as in the real
/// presenter until its scroll host enables them), through an inner <see cref="ScrollViewer"/> without scroll bars. A line is
/// 16 pixels, the wheel step 48 and a page the size of the viewport. <see cref="ScrollOwner"/> is stored.
/// <see cref="SizesContentToTemplatedParent"/> is stored: the engine has no templated parent to size the content to.
/// </summary>
public sealed class ScrollContentPresenter : ContentPresenter
{
	const double Line = 16;
	const double Wheel = 48;

	readonly ScrollViewer _viewer = new ScrollViewer
	{
		HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
		VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
	};

	bool _canHorizontal, _canVertical;

	public ScrollContentPresenter()
	{
		_viewer.HorizontalAlignment = HorizontalAlignment.Stretch;
		_viewer.VerticalAlignment = VerticalAlignment.Stretch;
		var peer = (global::System.Windows.Controls.ContentControl)Peer;
		peer.HorizontalContentAlignment = global::System.Windows.HorizontalAlignment.Stretch;
		peer.VerticalContentAlignment = global::System.Windows.VerticalAlignment.Stretch;
	}

	public static DependencyProperty CanContentRenderOutsideBoundsProperty { get; } = DependencyProperty.Register(
		nameof(CanContentRenderOutsideBounds), typeof(bool), typeof(ScrollContentPresenter), new PropertyMetadata(false));

	public static DependencyProperty SizesContentToTemplatedParentProperty { get; } = DependencyProperty.Register(
		nameof(SizesContentToTemplatedParent), typeof(bool), typeof(ScrollContentPresenter), new PropertyMetadata(false));

	/// <summary>Whether the content may paint outside the viewport (it is clipped to it by default).</summary>
	public bool CanContentRenderOutsideBounds
	{
		get => (bool)GetValue(CanContentRenderOutsideBoundsProperty);
		set => SetValue(CanContentRenderOutsideBoundsProperty, value);
	}

	public bool SizesContentToTemplatedParent
	{
		get => (bool)GetValue(SizesContentToTemplatedParentProperty);
		set => SetValue(SizesContentToTemplatedParentProperty, value);
	}

	public bool CanHorizontallyScroll
	{
		get => _canHorizontal;
		set
		{
			_canHorizontal = value;
			_viewer.HorizontalScrollBarVisibility = value ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Disabled;
		}
	}

	public bool CanVerticallyScroll
	{
		get => _canVertical;
		set
		{
			_canVertical = value;
			_viewer.VerticalScrollBarVisibility = value ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Disabled;
		}
	}

	/// <summary>The object that owns the scrolling (stored).</summary>
	public object ScrollOwner { get; set; } = null!;

	public double ExtentWidth => _viewer.ExtentWidth;

	public double ExtentHeight => _viewer.ExtentHeight;

	public double ViewportWidth => _viewer.ViewportWidth;

	public double ViewportHeight => _viewer.ViewportHeight;

	public double HorizontalOffset => _viewer.HorizontalOffset;

	public double VerticalOffset => _viewer.VerticalOffset;

	public void SetHorizontalOffset(double offset) => _viewer.ScrollToHorizontalOffset(offset);

	public void SetVerticalOffset(double offset) => _viewer.ScrollToVerticalOffset(offset);

	public void LineUp() => SetVerticalOffset(VerticalOffset - Line);

	public void LineDown() => SetVerticalOffset(VerticalOffset + Line);

	public void LineLeft() => SetHorizontalOffset(HorizontalOffset - Line);

	public void LineRight() => SetHorizontalOffset(HorizontalOffset + Line);

	public void PageUp() => SetVerticalOffset(VerticalOffset - ViewportHeight);

	public void PageDown() => SetVerticalOffset(VerticalOffset + ViewportHeight);

	public void PageLeft() => SetHorizontalOffset(HorizontalOffset - ViewportWidth);

	public void PageRight() => SetHorizontalOffset(HorizontalOffset + ViewportWidth);

	public void MouseWheelUp() => SetVerticalOffset(VerticalOffset - Wheel);

	public void MouseWheelDown() => SetVerticalOffset(VerticalOffset + Wheel);

	public void MouseWheelLeft() => SetHorizontalOffset(HorizontalOffset - Wheel);

	public void MouseWheelRight() => SetHorizontalOffset(HorizontalOffset + Wheel);

	/// <summary>
	/// Scrolls the least that brings <paramref name="rectangle"/> of <paramref name="visual"/> (a descendant of the content)
	/// into view and returns the part of it that is visible.
	/// </summary>
	public Rect MakeVisible(UIElement visual, Rect rectangle)
	{
		if (visual == null)
			return default;
		var content = ((global::System.Windows.Controls.ScrollViewer)_viewer.Peer).Content as Wpf.FrameworkElement;
		if (content == null || !content.HasBackingWidget || !visual.Peer.HasBackingWidget
			|| !visual.Peer.Widget.ComputeBounds(content.Widget, out var bounds))
			return default;
		double left = bounds.X + rectangle.X, top = bounds.Y + rectangle.Y;
		if (CanHorizontallyScroll)
			SetHorizontalOffset(Reveal(HorizontalOffset, ViewportWidth, left, rectangle.Width));
		if (CanVerticallyScroll)
			SetVerticalOffset(Reveal(VerticalOffset, ViewportHeight, top, rectangle.Height));
		double x = global::System.Math.Max(left, HorizontalOffset), y = global::System.Math.Max(top, VerticalOffset);
		double right = global::System.Math.Min(left + rectangle.Width, HorizontalOffset + ViewportWidth);
		double bottom = global::System.Math.Min(top + rectangle.Height, VerticalOffset + ViewportHeight);
		return new Rect(x - HorizontalOffset, y - VerticalOffset, global::System.Math.Max(0, right - x),
			global::System.Math.Max(0, bottom - y));
	}

	// The offset that shows [start, start + size) in a viewport at `offset`, moving as little as possible.
	static double Reveal(double offset, double viewport, double start, double size)
	{
		if (start < offset)
			return start;
		if (start + size > offset + viewport)
			return global::System.Math.Min(start, start + size - viewport);
		return offset;
	}

	internal override object? Hosted(object? presented)
	{
		_viewer.Content = presented!;
		return _viewer;
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _viewer };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == CanContentRenderOutsideBoundsProperty)
			_viewer.Peer.ClipToBounds = !(bool)value!;
	}
}
