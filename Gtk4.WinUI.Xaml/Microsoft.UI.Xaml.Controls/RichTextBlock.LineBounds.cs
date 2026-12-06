namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// <c>LineStackingStrategy</c>, <c>TextLineBounds</c> and <c>OpticalMarginAlignment</c> of the RichTextBlock. They are stored
/// and not applied: a GTK label has no line-box or side-bearing control, so the lines keep their natural boxes.
/// </summary>
public sealed partial class RichTextBlock
{
	public static DependencyProperty LineStackingStrategyProperty { get; } = DependencyProperty.Register(
		nameof(LineStackingStrategy), typeof(LineStackingStrategy), typeof(RichTextBlock),
		new PropertyMetadata(LineStackingStrategy.MaxHeight));

	public static DependencyProperty OpticalMarginAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(OpticalMarginAlignment), typeof(OpticalMarginAlignment), typeof(RichTextBlock),
		new PropertyMetadata(OpticalMarginAlignment.None));

	public static DependencyProperty TextLineBoundsProperty { get; } = DependencyProperty.Register(
		nameof(TextLineBounds), typeof(TextLineBounds), typeof(RichTextBlock), new PropertyMetadata(TextLineBounds.Full));

	public LineStackingStrategy LineStackingStrategy
	{
		get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
		set => SetValue(LineStackingStrategyProperty, value);
	}

	public OpticalMarginAlignment OpticalMarginAlignment
	{
		get => (OpticalMarginAlignment)GetValue(OpticalMarginAlignmentProperty);
		set => SetValue(OpticalMarginAlignmentProperty, value);
	}

	public TextLineBounds TextLineBounds
	{
		get => (TextLineBounds)GetValue(TextLineBoundsProperty);
		set => SetValue(TextLineBoundsProperty, value);
	}
}
