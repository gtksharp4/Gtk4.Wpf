using System;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The panel of an InfoBar's text and buttons. It lays its children out in one row when they fit the width, each with
/// its <see cref="GetHorizontalOrientationMargin"/> around it and the <see cref="HorizontalOrientationPadding"/> around
/// the row; when they do not fit it stacks them in a column, each with its <see cref="GetVerticalOrientationMargin"/>
/// and inside the <see cref="VerticalOrientationPadding"/>. In a row the children keep their own height and sit at the
/// top; in a column each takes the whole width.
/// </summary>
public class InfoBarPanel : Panel
{
	bool _vertical;

	public InfoBarPanel()
	{
	}

	public static DependencyProperty HorizontalOrientationMarginProperty { get; } =
		DependencyProperty.RegisterAttached("HorizontalOrientationMargin", typeof(Thickness), typeof(InfoBarPanel),
			new PropertyMetadata(default(Thickness), OnChildMarginChanged));

	public static DependencyProperty HorizontalOrientationPaddingProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalOrientationPadding), typeof(Thickness), typeof(InfoBarPanel),
		new PropertyMetadata(default(Thickness), OnPaddingChanged));

	public static DependencyProperty VerticalOrientationMarginProperty { get; } =
		DependencyProperty.RegisterAttached("VerticalOrientationMargin", typeof(Thickness), typeof(InfoBarPanel),
			new PropertyMetadata(default(Thickness), OnChildMarginChanged));

	public static DependencyProperty VerticalOrientationPaddingProperty { get; } = DependencyProperty.Register(
		nameof(VerticalOrientationPadding), typeof(Thickness), typeof(InfoBarPanel),
		new PropertyMetadata(default(Thickness), OnPaddingChanged));

	public Thickness HorizontalOrientationPadding
	{
		get => (Thickness)GetValue(HorizontalOrientationPaddingProperty);
		set => SetValue(HorizontalOrientationPaddingProperty, value);
	}

	public Thickness VerticalOrientationPadding
	{
		get => (Thickness)GetValue(VerticalOrientationPaddingProperty);
		set => SetValue(VerticalOrientationPaddingProperty, value);
	}

	public static Thickness GetHorizontalOrientationMargin(DependencyObject @object) =>
		(Thickness)Check(@object).GetValue(HorizontalOrientationMarginProperty);

	public static void SetHorizontalOrientationMargin(DependencyObject @object, Thickness value) =>
		Check(@object).SetValue(HorizontalOrientationMarginProperty, value);

	public static Thickness GetVerticalOrientationMargin(DependencyObject @object) =>
		(Thickness)Check(@object).GetValue(VerticalOrientationMarginProperty);

	public static void SetVerticalOrientationMargin(DependencyObject @object, Thickness value) =>
		Check(@object).SetValue(VerticalOrientationMarginProperty, value);

	/// <summary>Whether the last measure stacked the children in a column.</summary>
	internal bool IsVertical => _vertical;

	internal override void OnChildrenChanged() => ((HostedPanel)Peer).InvalidateHost();

	static DependencyObject Check(DependencyObject o) => o ?? throw new ArgumentNullException("object");

	static void OnChildMarginChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is FrameworkElement { ParentCore: InfoBarPanel panel })
			panel.InvalidateMeasure();
	}

	static void OnPaddingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((InfoBarPanel)d).InvalidateMeasure();

	protected override Size MeasureOverride(Size availableSize)
	{
		var padding = HorizontalOrientationPadding;
		var visible = Visible();
		// A row: every child at its natural width.
		double rowWidth = padding.Left + padding.Right, rowHeight = 0;
		foreach (var child in visible)
		{
			child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			var m = GetHorizontalOrientationMargin(child);
			rowWidth += child.DesiredSize.Width + m.Left + m.Right;
			rowHeight = Math.Max(rowHeight, child.DesiredSize.Height + m.Top + m.Bottom);
		}
		_vertical = !double.IsPositiveInfinity(availableSize.Width) && rowWidth > availableSize.Width;
		if (!_vertical)
			return new Size(rowWidth, rowHeight + padding.Top + padding.Bottom);
		var vp = VerticalOrientationPadding;
		double width = Math.Max(0, availableSize.Width - vp.Left - vp.Right);
		double maxWidth = 0, height = vp.Top + vp.Bottom;
		foreach (var child in visible)
		{
			var m = GetVerticalOrientationMargin(child);
			child.Measure(new Size(Math.Max(0, width - m.Left - m.Right), double.PositiveInfinity));
			maxWidth = Math.Max(maxWidth, child.DesiredSize.Width + m.Left + m.Right);
			height += child.DesiredSize.Height + m.Top + m.Bottom;
		}
		return new Size(Math.Min(availableSize.Width, maxWidth + vp.Left + vp.Right), height);
	}

	protected override Size ArrangeOverride(Size finalSize)
	{
		var visible = Visible();
		if (!_vertical)
		{
			var padding = HorizontalOrientationPadding;
			double x = padding.Left;
			foreach (var child in visible)
			{
				var m = GetHorizontalOrientationMargin(child);
				x += m.Left;
				child.Arrange(new Rect(x, padding.Top + m.Top, child.DesiredSize.Width, child.DesiredSize.Height));
				x += child.DesiredSize.Width + m.Right;
			}
			return finalSize;
		}
		var vp = VerticalOrientationPadding;
		double y = vp.Top;
		foreach (var child in visible)
		{
			var m = GetVerticalOrientationMargin(child);
			y += m.Top;
			double width = Math.Max(0, finalSize.Width - vp.Left - vp.Right - m.Left - m.Right);
			child.Arrange(new Rect(vp.Left + m.Left, y, width, child.DesiredSize.Height));
			y += child.DesiredSize.Height + m.Bottom;
		}
		return finalSize;
	}

	global::System.Collections.Generic.List<UIElement> Visible()
	{
		var list = new global::System.Collections.Generic.List<UIElement>();
		foreach (var child in Children)
			if (child.Visibility != Visibility.Collapsed)
				list.Add(child);
		return list;
	}
}
