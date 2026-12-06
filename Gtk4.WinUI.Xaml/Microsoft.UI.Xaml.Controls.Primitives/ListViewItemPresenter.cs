using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls.Primitives;


public partial class ListViewItemPresenter : ContentPresenter
{
	public ListViewItemPresenter()
	{
		InitializePresenter();
	}

	public static DependencyProperty CheckBoxBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxCornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxCornerRadius), typeof(CornerRadius), typeof(ListViewItemPresenter),
		new PropertyMetadata(default(CornerRadius), OnStateBrushChanged));

	public static DependencyProperty CheckBoxDisabledBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxDisabledBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxDisabledBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxDisabledBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxPointerOverBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxPointerOverBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxPointerOverBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxPointerOverBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxPressedBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxPressedBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxPressedBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxPressedBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxSelectedBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxSelectedBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxSelectedDisabledBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxSelectedDisabledBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxSelectedPointerOverBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxSelectedPointerOverBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBoxSelectedPressedBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBoxSelectedPressedBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckDisabledBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckDisabledBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckHintBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckHintBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckModeProperty { get; } = DependencyProperty.Register(
		nameof(CheckMode), typeof(ListViewItemPresenterCheckMode), typeof(ListViewItemPresenter),
		new PropertyMetadata(ListViewItemPresenterCheckMode.Inline, OnStateBrushChanged));

	public static DependencyProperty CheckPressedBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckPressedBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty CheckSelectingBrushProperty { get; } = DependencyProperty.Register(
		nameof(CheckSelectingBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty ContentMarginProperty { get; } = DependencyProperty.Register(
		nameof(ContentMargin), typeof(Thickness), typeof(ListViewItemPresenter),
		new PropertyMetadata(default(Thickness), OnStateBrushChanged));

	public static DependencyProperty DisabledOpacityProperty { get; } = DependencyProperty.Register(
		nameof(DisabledOpacity), typeof(double), typeof(ListViewItemPresenter),
		new PropertyMetadata(0.55, OnStateBrushChanged));

	public static DependencyProperty DragBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(DragBackground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty DragForegroundProperty { get; } = DependencyProperty.Register(
		nameof(DragForeground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty DragOpacityProperty { get; } = DependencyProperty.Register(
		nameof(DragOpacity), typeof(double), typeof(ListViewItemPresenter),
		new PropertyMetadata(0.8, OnStateBrushChanged));

	public static DependencyProperty FocusBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(FocusBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty FocusSecondaryBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(FocusSecondaryBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty ListViewItemPresenterHorizontalContentAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(ListViewItemPresenterHorizontalContentAlignment), typeof(HorizontalAlignment), typeof(ListViewItemPresenter),
		new PropertyMetadata(HorizontalAlignment.Center, OnStateBrushChanged));

	public static DependencyProperty ListViewItemPresenterPaddingProperty { get; } = DependencyProperty.Register(
		nameof(ListViewItemPresenterPadding), typeof(Thickness), typeof(ListViewItemPresenter),
		new PropertyMetadata(default(Thickness), OnStateBrushChanged));

	public static DependencyProperty ListViewItemPresenterVerticalContentAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(ListViewItemPresenterVerticalContentAlignment), typeof(VerticalAlignment), typeof(ListViewItemPresenter),
		new PropertyMetadata(VerticalAlignment.Center, OnStateBrushChanged));

	public static DependencyProperty PlaceholderBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderBackground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty PointerOverBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(PointerOverBackground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty PointerOverBackgroundMarginProperty { get; } = DependencyProperty.Register(
		nameof(PointerOverBackgroundMargin), typeof(Thickness), typeof(ListViewItemPresenter),
		new PropertyMetadata(default(Thickness), OnStateBrushChanged));

	public static DependencyProperty PointerOverBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(PointerOverBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty PointerOverForegroundProperty { get; } = DependencyProperty.Register(
		nameof(PointerOverForeground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty PressedBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(PressedBackground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty ReorderHintOffsetProperty { get; } = DependencyProperty.Register(
		nameof(ReorderHintOffset), typeof(double), typeof(ListViewItemPresenter),
		new PropertyMetadata(0.0, OnStateBrushChanged));

	public static DependencyProperty RevealBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(RevealBackground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty RevealBackgroundShowsAboveContentProperty { get; } = DependencyProperty.Register(
		nameof(RevealBackgroundShowsAboveContent), typeof(bool), typeof(ListViewItemPresenter),
		new PropertyMetadata(false, OnStateBrushChanged));

	public static DependencyProperty RevealBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(RevealBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty RevealBorderThicknessProperty { get; } = DependencyProperty.Register(
		nameof(RevealBorderThickness), typeof(Thickness), typeof(ListViewItemPresenter),
		new PropertyMetadata(default(Thickness), OnStateBrushChanged));

	public static DependencyProperty SelectedBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedBackground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectedBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedBorderThicknessProperty { get; } = DependencyProperty.Register(
		nameof(SelectedBorderThickness), typeof(Thickness), typeof(ListViewItemPresenter),
		new PropertyMetadata(default(Thickness), OnStateBrushChanged));

	public static DependencyProperty SelectedDisabledBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedDisabledBackground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedDisabledBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectedDisabledBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedForegroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedForeground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedInnerBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectedInnerBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedPointerOverBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedPointerOverBackground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedPointerOverBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectedPointerOverBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedPressedBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedPressedBackground), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectedPressedBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectedPressedBorderBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectionCheckMarkVisualEnabledProperty { get; } = DependencyProperty.Register(
		nameof(SelectionCheckMarkVisualEnabled), typeof(bool), typeof(ListViewItemPresenter),
		new PropertyMetadata(true, OnStateBrushChanged));

	public static DependencyProperty SelectionIndicatorBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectionIndicatorBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectionIndicatorCornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(SelectionIndicatorCornerRadius), typeof(CornerRadius), typeof(ListViewItemPresenter),
		new PropertyMetadata(default(CornerRadius), OnStateBrushChanged));

	public static DependencyProperty SelectionIndicatorDisabledBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectionIndicatorDisabledBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectionIndicatorModeProperty { get; } = DependencyProperty.Register(
		nameof(SelectionIndicatorMode), typeof(ListViewItemPresenterSelectionIndicatorMode), typeof(ListViewItemPresenter),
		new PropertyMetadata(ListViewItemPresenterSelectionIndicatorMode.Inline, OnStateBrushChanged));

	public static DependencyProperty SelectionIndicatorPointerOverBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectionIndicatorPointerOverBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectionIndicatorPressedBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectionIndicatorPressedBrush), typeof(Brush), typeof(ListViewItemPresenter),
		new PropertyMetadata(null!, OnStateBrushChanged));

	public static DependencyProperty SelectionIndicatorVisualEnabledProperty { get; } = DependencyProperty.Register(
		nameof(SelectionIndicatorVisualEnabled), typeof(bool), typeof(ListViewItemPresenter),
		new PropertyMetadata(true, OnStateBrushChanged));

	public Brush CheckBoxBorderBrush
	{
		get => (Brush)GetValue(CheckBoxBorderBrushProperty);
		set => SetValue(CheckBoxBorderBrushProperty, value);
	}

	public Brush CheckBoxBrush
	{
		get => (Brush)GetValue(CheckBoxBrushProperty);
		set => SetValue(CheckBoxBrushProperty, value);
	}

	public CornerRadius CheckBoxCornerRadius
	{
		get => (CornerRadius)GetValue(CheckBoxCornerRadiusProperty);
		set => SetValue(CheckBoxCornerRadiusProperty, value);
	}

	public Brush CheckBoxDisabledBorderBrush
	{
		get => (Brush)GetValue(CheckBoxDisabledBorderBrushProperty);
		set => SetValue(CheckBoxDisabledBorderBrushProperty, value);
	}

	public Brush CheckBoxDisabledBrush
	{
		get => (Brush)GetValue(CheckBoxDisabledBrushProperty);
		set => SetValue(CheckBoxDisabledBrushProperty, value);
	}

	public Brush CheckBoxPointerOverBorderBrush
	{
		get => (Brush)GetValue(CheckBoxPointerOverBorderBrushProperty);
		set => SetValue(CheckBoxPointerOverBorderBrushProperty, value);
	}

	public Brush CheckBoxPointerOverBrush
	{
		get => (Brush)GetValue(CheckBoxPointerOverBrushProperty);
		set => SetValue(CheckBoxPointerOverBrushProperty, value);
	}

	public Brush CheckBoxPressedBorderBrush
	{
		get => (Brush)GetValue(CheckBoxPressedBorderBrushProperty);
		set => SetValue(CheckBoxPressedBorderBrushProperty, value);
	}

	public Brush CheckBoxPressedBrush
	{
		get => (Brush)GetValue(CheckBoxPressedBrushProperty);
		set => SetValue(CheckBoxPressedBrushProperty, value);
	}

	public Brush CheckBoxSelectedBrush
	{
		get => (Brush)GetValue(CheckBoxSelectedBrushProperty);
		set => SetValue(CheckBoxSelectedBrushProperty, value);
	}

	public Brush CheckBoxSelectedDisabledBrush
	{
		get => (Brush)GetValue(CheckBoxSelectedDisabledBrushProperty);
		set => SetValue(CheckBoxSelectedDisabledBrushProperty, value);
	}

	public Brush CheckBoxSelectedPointerOverBrush
	{
		get => (Brush)GetValue(CheckBoxSelectedPointerOverBrushProperty);
		set => SetValue(CheckBoxSelectedPointerOverBrushProperty, value);
	}

	public Brush CheckBoxSelectedPressedBrush
	{
		get => (Brush)GetValue(CheckBoxSelectedPressedBrushProperty);
		set => SetValue(CheckBoxSelectedPressedBrushProperty, value);
	}

	public Brush CheckBrush
	{
		get => (Brush)GetValue(CheckBrushProperty);
		set => SetValue(CheckBrushProperty, value);
	}

	public Brush CheckDisabledBrush
	{
		get => (Brush)GetValue(CheckDisabledBrushProperty);
		set => SetValue(CheckDisabledBrushProperty, value);
	}

	public Brush CheckHintBrush
	{
		get => (Brush)GetValue(CheckHintBrushProperty);
		set => SetValue(CheckHintBrushProperty, value);
	}

	public ListViewItemPresenterCheckMode CheckMode
	{
		get => (ListViewItemPresenterCheckMode)GetValue(CheckModeProperty);
		set => SetValue(CheckModeProperty, value);
	}

	public Brush CheckPressedBrush
	{
		get => (Brush)GetValue(CheckPressedBrushProperty);
		set => SetValue(CheckPressedBrushProperty, value);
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

	public Brush FocusSecondaryBorderBrush
	{
		get => (Brush)GetValue(FocusSecondaryBorderBrushProperty);
		set => SetValue(FocusSecondaryBorderBrushProperty, value);
	}

	public HorizontalAlignment ListViewItemPresenterHorizontalContentAlignment
	{
		get => (HorizontalAlignment)GetValue(ListViewItemPresenterHorizontalContentAlignmentProperty);
		set => SetValue(ListViewItemPresenterHorizontalContentAlignmentProperty, value);
	}

	public Thickness ListViewItemPresenterPadding
	{
		get => (Thickness)GetValue(ListViewItemPresenterPaddingProperty);
		set => SetValue(ListViewItemPresenterPaddingProperty, value);
	}

	public VerticalAlignment ListViewItemPresenterVerticalContentAlignment
	{
		get => (VerticalAlignment)GetValue(ListViewItemPresenterVerticalContentAlignmentProperty);
		set => SetValue(ListViewItemPresenterVerticalContentAlignmentProperty, value);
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

	public Brush PointerOverBorderBrush
	{
		get => (Brush)GetValue(PointerOverBorderBrushProperty);
		set => SetValue(PointerOverBorderBrushProperty, value);
	}

	public Brush PointerOverForeground
	{
		get => (Brush)GetValue(PointerOverForegroundProperty);
		set => SetValue(PointerOverForegroundProperty, value);
	}

	public Brush PressedBackground
	{
		get => (Brush)GetValue(PressedBackgroundProperty);
		set => SetValue(PressedBackgroundProperty, value);
	}

	public double ReorderHintOffset
	{
		get => (double)GetValue(ReorderHintOffsetProperty);
		set => SetValue(ReorderHintOffsetProperty, value);
	}

	public Brush RevealBackground
	{
		get => (Brush)GetValue(RevealBackgroundProperty);
		set => SetValue(RevealBackgroundProperty, value);
	}

	public bool RevealBackgroundShowsAboveContent
	{
		get => (bool)GetValue(RevealBackgroundShowsAboveContentProperty);
		set => SetValue(RevealBackgroundShowsAboveContentProperty, value);
	}

	public Brush RevealBorderBrush
	{
		get => (Brush)GetValue(RevealBorderBrushProperty);
		set => SetValue(RevealBorderBrushProperty, value);
	}

	public Thickness RevealBorderThickness
	{
		get => (Thickness)GetValue(RevealBorderThicknessProperty);
		set => SetValue(RevealBorderThicknessProperty, value);
	}

	public Brush SelectedBackground
	{
		get => (Brush)GetValue(SelectedBackgroundProperty);
		set => SetValue(SelectedBackgroundProperty, value);
	}

	public Brush SelectedBorderBrush
	{
		get => (Brush)GetValue(SelectedBorderBrushProperty);
		set => SetValue(SelectedBorderBrushProperty, value);
	}

	public Thickness SelectedBorderThickness
	{
		get => (Thickness)GetValue(SelectedBorderThicknessProperty);
		set => SetValue(SelectedBorderThicknessProperty, value);
	}

	public Brush SelectedDisabledBackground
	{
		get => (Brush)GetValue(SelectedDisabledBackgroundProperty);
		set => SetValue(SelectedDisabledBackgroundProperty, value);
	}

	public Brush SelectedDisabledBorderBrush
	{
		get => (Brush)GetValue(SelectedDisabledBorderBrushProperty);
		set => SetValue(SelectedDisabledBorderBrushProperty, value);
	}

	public Brush SelectedForeground
	{
		get => (Brush)GetValue(SelectedForegroundProperty);
		set => SetValue(SelectedForegroundProperty, value);
	}

	public Brush SelectedInnerBorderBrush
	{
		get => (Brush)GetValue(SelectedInnerBorderBrushProperty);
		set => SetValue(SelectedInnerBorderBrushProperty, value);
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

	public Brush SelectedPressedBackground
	{
		get => (Brush)GetValue(SelectedPressedBackgroundProperty);
		set => SetValue(SelectedPressedBackgroundProperty, value);
	}

	public Brush SelectedPressedBorderBrush
	{
		get => (Brush)GetValue(SelectedPressedBorderBrushProperty);
		set => SetValue(SelectedPressedBorderBrushProperty, value);
	}

	public bool SelectionCheckMarkVisualEnabled
	{
		get => (bool)GetValue(SelectionCheckMarkVisualEnabledProperty);
		set => SetValue(SelectionCheckMarkVisualEnabledProperty, value);
	}

	public Brush SelectionIndicatorBrush
	{
		get => (Brush)GetValue(SelectionIndicatorBrushProperty);
		set => SetValue(SelectionIndicatorBrushProperty, value);
	}

	public CornerRadius SelectionIndicatorCornerRadius
	{
		get => (CornerRadius)GetValue(SelectionIndicatorCornerRadiusProperty);
		set => SetValue(SelectionIndicatorCornerRadiusProperty, value);
	}

	public Brush SelectionIndicatorDisabledBrush
	{
		get => (Brush)GetValue(SelectionIndicatorDisabledBrushProperty);
		set => SetValue(SelectionIndicatorDisabledBrushProperty, value);
	}

	public ListViewItemPresenterSelectionIndicatorMode SelectionIndicatorMode
	{
		get => (ListViewItemPresenterSelectionIndicatorMode)GetValue(SelectionIndicatorModeProperty);
		set => SetValue(SelectionIndicatorModeProperty, value);
	}

	public Brush SelectionIndicatorPointerOverBrush
	{
		get => (Brush)GetValue(SelectionIndicatorPointerOverBrushProperty);
		set => SetValue(SelectionIndicatorPointerOverBrushProperty, value);
	}

	public Brush SelectionIndicatorPressedBrush
	{
		get => (Brush)GetValue(SelectionIndicatorPressedBrushProperty);
		set => SetValue(SelectionIndicatorPressedBrushProperty, value);
	}

	public bool SelectionIndicatorVisualEnabled
	{
		get => (bool)GetValue(SelectionIndicatorVisualEnabledProperty);
		set => SetValue(SelectionIndicatorVisualEnabledProperty, value);
	}
}
