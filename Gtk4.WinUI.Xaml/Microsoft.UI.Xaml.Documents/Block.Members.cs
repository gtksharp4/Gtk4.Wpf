using Microsoft.UI.Xaml.Documents;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// Per-block text layout settings. The engine draws all the blocks of a RichTextBlock as one label, so these are
/// stored and not applied; HorizontalTextAlignment and TextAlignment are the same setting.
/// </summary>
public partial class Block
{
	public static DependencyProperty HorizontalTextAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalTextAlignment), typeof(TextAlignment), typeof(Block), new PropertyMetadata(TextAlignment.Left));

	public static DependencyProperty LineHeightProperty { get; } = DependencyProperty.Register(
		nameof(LineHeight), typeof(double), typeof(Block), new PropertyMetadata(0.0));

	public static DependencyProperty MarginProperty { get; } = DependencyProperty.Register(
		nameof(Margin), typeof(Thickness), typeof(Block), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty TextAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(TextAlignment), typeof(TextAlignment), typeof(Block), new PropertyMetadata(TextAlignment.Left));

	public TextAlignment HorizontalTextAlignment
	{
		get => (TextAlignment)GetValue(HorizontalTextAlignmentProperty);
		set { SetValue(HorizontalTextAlignmentProperty, value); SetValue(TextAlignmentProperty, value); }
	}

	public double LineHeight
	{
		get => (double)GetValue(LineHeightProperty);
		set => SetValue(LineHeightProperty, value);
	}

	public Thickness Margin
	{
		get => (Thickness)GetValue(MarginProperty);
		set => SetValue(MarginProperty, value);
	}

	public TextAlignment TextAlignment
	{
		get => (TextAlignment)GetValue(TextAlignmentProperty);
		set { SetValue(TextAlignmentProperty, value); SetValue(HorizontalTextAlignmentProperty, value); }
	}
}
