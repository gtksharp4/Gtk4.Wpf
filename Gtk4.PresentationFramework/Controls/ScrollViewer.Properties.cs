namespace System.Windows.Controls;

// Read-only scroll values as dependency properties (WPF), refreshed from the native adjustments.
public partial class ScrollViewer
{
	static DependencyPropertyKey ReadOnlyDouble(string name) =>
		DependencyProperty.RegisterReadOnly(name, typeof(double), typeof(ScrollViewer), new PropertyMetadata(0.0));

	static readonly DependencyPropertyKey _horizontalOffsetKey = ReadOnlyDouble("HorizontalOffset");
	static readonly DependencyPropertyKey _verticalOffsetKey = ReadOnlyDouble("VerticalOffset");
	static readonly DependencyPropertyKey _extentWidthKey = ReadOnlyDouble("ExtentWidth");
	static readonly DependencyPropertyKey _extentHeightKey = ReadOnlyDouble("ExtentHeight");
	static readonly DependencyPropertyKey _viewportWidthKey = ReadOnlyDouble("ViewportWidth");
	static readonly DependencyPropertyKey _viewportHeightKey = ReadOnlyDouble("ViewportHeight");
	static readonly DependencyPropertyKey _scrollableWidthKey = ReadOnlyDouble("ScrollableWidth");
	static readonly DependencyPropertyKey _scrollableHeightKey = ReadOnlyDouble("ScrollableHeight");

	static readonly DependencyPropertyKey _computedHorizontalKey = DependencyProperty.RegisterReadOnly(
		"ComputedHorizontalScrollBarVisibility", typeof(Visibility), typeof(ScrollViewer),
		new PropertyMetadata(Visibility.Collapsed));

	static readonly DependencyPropertyKey _computedVerticalKey = DependencyProperty.RegisterReadOnly(
		"ComputedVerticalScrollBarVisibility", typeof(Visibility), typeof(ScrollViewer),
		new PropertyMetadata(Visibility.Collapsed));

	/// <summary>Identifies <see cref="HorizontalOffset"/>.</summary>
	public static readonly DependencyProperty HorizontalOffsetProperty = _horizontalOffsetKey.DependencyProperty;

	/// <summary>Identifies <see cref="VerticalOffset"/>.</summary>
	public static readonly DependencyProperty VerticalOffsetProperty = _verticalOffsetKey.DependencyProperty;

	/// <summary>Identifies <see cref="ExtentWidth"/>.</summary>
	public static readonly DependencyProperty ExtentWidthProperty = _extentWidthKey.DependencyProperty;

	/// <summary>Identifies <see cref="ExtentHeight"/>.</summary>
	public static readonly DependencyProperty ExtentHeightProperty = _extentHeightKey.DependencyProperty;

	/// <summary>Identifies <see cref="ViewportWidth"/>.</summary>
	public static readonly DependencyProperty ViewportWidthProperty = _viewportWidthKey.DependencyProperty;

	/// <summary>Identifies <see cref="ViewportHeight"/>.</summary>
	public static readonly DependencyProperty ViewportHeightProperty = _viewportHeightKey.DependencyProperty;

	/// <summary>Identifies <see cref="ScrollableWidth"/>.</summary>
	public static readonly DependencyProperty ScrollableWidthProperty = _scrollableWidthKey.DependencyProperty;

	/// <summary>Identifies <see cref="ScrollableHeight"/>.</summary>
	public static readonly DependencyProperty ScrollableHeightProperty = _scrollableHeightKey.DependencyProperty;

	/// <summary>Identifies <see cref="ComputedHorizontalScrollBarVisibility"/>.</summary>
	public static readonly DependencyProperty ComputedHorizontalScrollBarVisibilityProperty =
		_computedHorizontalKey.DependencyProperty;

	/// <summary>Identifies <see cref="ComputedVerticalScrollBarVisibility"/>.</summary>
	public static readonly DependencyProperty ComputedVerticalScrollBarVisibilityProperty =
		_computedVerticalKey.DependencyProperty;

	/// <summary>Whether the horizontal scroll bar is shown, as computed from its visibility and the extent.</summary>
	public Visibility ComputedHorizontalScrollBarVisibility =>
		(Visibility)GetValue(ComputedHorizontalScrollBarVisibilityProperty)!;

	/// <summary>Whether the vertical scroll bar is shown, as computed from its visibility and the extent.</summary>
	public Visibility ComputedVerticalScrollBarVisibility =>
		(Visibility)GetValue(ComputedVerticalScrollBarVisibilityProperty)!;

	static Visibility ComputeBar(ScrollBarVisibility policy, double scrollable) => policy switch
	{
		ScrollBarVisibility.Visible => Visibility.Visible,
		ScrollBarVisibility.Auto => scrollable > 0 ? Visibility.Visible : Visibility.Collapsed,
		_ => Visibility.Collapsed,
	};

	// Pushes the live adjustment values into the read-only DPs (and so into bindings and TemplateBindings).
	void RefreshScrollProperties()
	{
		SetValue(_horizontalOffsetKey, HorizontalOffset);
		SetValue(_verticalOffsetKey, VerticalOffset);
		SetValue(_extentWidthKey, ExtentWidth);
		SetValue(_extentHeightKey, ExtentHeight);
		SetValue(_viewportWidthKey, ViewportWidth);
		SetValue(_viewportHeightKey, ViewportHeight);
		SetValue(_scrollableWidthKey, ScrollableWidth);
		SetValue(_scrollableHeightKey, ScrollableHeight);
		SetValue(_computedHorizontalKey, ComputeBar(HorizontalScrollBarVisibility, ScrollableWidth));
		SetValue(_computedVerticalKey, ComputeBar(VerticalScrollBarVisibility, ScrollableHeight));
	}

	/// <summary>Refreshes the scroll values after the scroll content changed (WPF <c>InvalidateScrollInfo</c>).</summary>
	public void InvalidateScrollInfo() => RefreshScrollProperties();
}
