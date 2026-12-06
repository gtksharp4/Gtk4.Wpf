using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls.Primitives;


public partial class GridViewItemPresenter : ContentPresenter
{
	public GridViewItemPresenter()
	{
		InitializePresenter();
	}

	public static DependencyProperty CheckBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBrush), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckHintBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckHintBrush), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckSelectingBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckSelectingBrush), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty ContentMarginProperty { get; } = DependencyProperty.Register(
		nameof(ContentMargin), typeof(Thickness), typeof(GridViewItemPresenter),
		new PropertyMetadata(default(Thickness), OnStateBrushChanged));

	public static DependencyProperty DisabledOpacityProperty { get; } = DependencyProperty.Register(
		nameof(DisabledOpacity), typeof(double), typeof(GridViewItemPresenter),
		new PropertyMetadata(0.55, OnStateBrushChanged));

	public static DependencyProperty DragBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(DragBackground), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty DragForegroundProperty { get; } = DependencyProperty.Register(
		nameof(DragForeground), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty DragOpacityProperty { get; } = DependencyProperty.Register(
		nameof(DragOpacity), typeof(double), typeof(GridViewItemPresenter),
		new PropertyMetadata(0.8, OnStateBrushChanged));

	public static DependencyProperty FocusBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(FocusBorderBrush), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty GridViewItemPresenterHorizontalContentAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(GridViewItemPresenterHorizontalContentAlignment), typeof(HorizontalAlignment), typeof(GridViewItemPresenter),
		new PropertyMetadata(HorizontalAlignment.Center, OnStateBrushChanged));

	public static DependencyProperty GridViewItemPresenterPaddingProperty { get; } = DependencyProperty.Register(
		nameof(GridViewItemPresenterPadding), typeof(Thickness), typeof(GridViewItemPresenter),
		new PropertyMetadata(default(Thickness), OnStateBrushChanged));

	public static DependencyProperty GridViewItemPresenterVerticalContentAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(GridViewItemPresenterVerticalContentAlignment), typeof(VerticalAlignment), typeof(GridViewItemPresenter),
		new PropertyMetadata(VerticalAlignment.Center, OnStateBrushChanged));

	public static DependencyProperty PlaceholderBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderBackground), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty PointerOverBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(PointerOverBackground), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty PointerOverBackgroundMarginProperty { get; } = DependencyProperty.Register(
		nameof(PointerOverBackgroundMargin), typeof(Thickness), typeof(GridViewItemPresenter),
		new PropertyMetadata(default(Thickness), OnStateBrushChanged));

	public static DependencyProperty ReorderHintOffsetProperty { get; } = DependencyProperty.Register(
		nameof(ReorderHintOffset), typeof(double), typeof(GridViewItemPresenter),
		new PropertyMetadata(0.0, OnStateBrushChanged));

	public static DependencyProperty SelectedBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedBackground), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedBorderThicknessProperty { get; } = DependencyProperty.Register(
		nameof(SelectedBorderThickness), typeof(Thickness), typeof(GridViewItemPresenter),
		new PropertyMetadata(default(Thickness), OnStateBrushChanged));

	public static DependencyProperty SelectedForegroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedForeground), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedPointerOverBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedPointerOverBackground), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedPointerOverBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectedPointerOverBorderBrush), typeof(Brush), typeof(GridViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectionCheckMarkVisualEnabledProperty { get; } = DependencyProperty.Register(
		nameof(SelectionCheckMarkVisualEnabled), typeof(bool), typeof(GridViewItemPresenter),
		new PropertyMetadata(true, OnStateBrushChanged));

	public Brush CheckBrush
	{
		get => (Brush)GetValue(CheckBrushProperty);
		set => SetValue(CheckBrushProperty, value);
	}

	public Brush CheckHintBrush
	{
		get => (Brush)GetValue(CheckHintBrushProperty);
		set => SetValue(CheckHintBrushProperty, value);
	}

	public Brush CheckSelectingBrush
	{
		get => (Brush)GetValue(CheckSelectingBrushProperty);
		set => SetValue(CheckSelectingBrushProperty, value);
	}

	public Thickness ContentMargin
	{
		get => (Thickness)GetValue(ContentMarginProperty);
		set => SetValue(ContentMarginProperty, value);
	}

	public double DisabledOpacity
	{
		get => (double)GetValue(DisabledOpacityProperty);
		set => SetValue(DisabledOpacityProperty, value);
	}

	public Brush DragBackground
	{
		get => (Brush)GetValue(DragBackgroundProperty);
		set => SetValue(DragBackgroundProperty, value);
	}

	public Brush DragForeground
	{
		get => (Brush)GetValue(DragForegroundProperty);
		set => SetValue(DragForegroundProperty, value);
	}

	public double DragOpacity
	{
		get => (double)GetValue(DragOpacityProperty);
		set => SetValue(DragOpacityProperty, value);
	}

	public Brush FocusBorderBrush
	{
		get => (Brush)GetValue(FocusBorderBrushProperty);
		set => SetValue(FocusBorderBrushProperty, value);
	}

	public HorizontalAlignment GridViewItemPresenterHorizontalContentAlignment
	{
		get => (HorizontalAlignment)GetValue(GridViewItemPresenterHorizontalContentAlignmentProperty);
		set => SetValue(GridViewItemPresenterHorizontalContentAlignmentProperty, value);
	}

	public Thickness GridViewItemPresenterPadding
	{
		get => (Thickness)GetValue(GridViewItemPresenterPaddingProperty);
		set => SetValue(GridViewItemPresenterPaddingProperty, value);
	}

	public VerticalAlignment GridViewItemPresenterVerticalContentAlignment
	{
		get => (VerticalAlignment)GetValue(GridViewItemPresenterVerticalContentAlignmentProperty);
		set => SetValue(GridViewItemPresenterVerticalContentAlignmentProperty, value);
	}

	public Brush PlaceholderBackground
	{
		get => (Brush)GetValue(PlaceholderBackgroundProperty);
		set => SetValue(PlaceholderBackgroundProperty, value);
	}

	public Brush PointerOverBackground
	{
		get => (Brush)GetValue(PointerOverBackgroundProperty);
		set => SetValue(PointerOverBackgroundProperty, value);
	}

	public Thickness PointerOverBackgroundMargin
	{
		get => (Thickness)GetValue(PointerOverBackgroundMarginProperty);
		set => SetValue(PointerOverBackgroundMarginProperty, value);
	}

	public double ReorderHintOffset
	{
		get => (double)GetValue(ReorderHintOffsetProperty);
		set => SetValue(ReorderHintOffsetProperty, value);
	}

	public Brush SelectedBackground
	{
		get => (Brush)GetValue(SelectedBackgroundProperty);
		set => SetValue(SelectedBackgroundProperty, value);
	}

	public Thickness SelectedBorderThickness
	{
		get => (Thickness)GetValue(SelectedBorderThicknessProperty);
		set => SetValue(SelectedBorderThicknessProperty, value);
	}

	public Brush SelectedForeground
	{
		get => (Brush)GetValue(SelectedForegroundProperty);
		set => SetValue(SelectedForegroundProperty, value);
	}

	public Brush SelectedPointerOverBackground
	{
		get => (Brush)GetValue(SelectedPointerOverBackgroundProperty);
		set => SetValue(SelectedPointerOverBackgroundProperty, value);
	}

	public Brush SelectedPointerOverBorderBrush
	{
		get => (Brush)GetValue(SelectedPointerOverBorderBrushProperty);
		set => SetValue(SelectedPointerOverBorderBrushProperty, value);
	}

	public bool SelectionCheckMarkVisualEnabled
	{
		get => (bool)GetValue(SelectionCheckMarkVisualEnabledProperty);
		set => SetValue(SelectionCheckMarkVisualEnabledProperty, value);
	}
}
