using System.Windows.Media;

namespace System.Windows.Documents;

/// <summary>
/// Base class for block-level flow-document elements.
/// Carries optional layout properties that influence Pango markup rendering.
/// </summary>
public abstract partial class Block : TextElement
{
	/// <summary>
	/// Outer margin. Default is auto (NaN on every side), as in WPF: a Paragraph, List or Table resolves auto to one
	/// line height above and below, any other block to zero.
	/// </summary>
	public Thickness Margin
	{
		get => (Thickness)GetValue(MarginProperty)!;
		set => SetValue(MarginProperty, value);
	}

	/// <summary>Identifies <see cref="Margin"/> (default: auto, NaN on every side).</summary>
	public static readonly DependencyProperty MarginProperty = DependencyProperty.Register(
		nameof(Margin), typeof(Thickness), typeof(Block),
		new FrameworkPropertyMetadata(new Thickness(double.NaN), FrameworkPropertyMetadataOptions.AffectsMeasure));

	/// <summary>Inner padding. Default is zero on all sides.</summary>
	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty)!;
		set => SetValue(PaddingProperty, value);
	}

	/// <summary>Identifies <see cref="Padding"/> (default: zero).</summary>
	public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(Block),
		new FrameworkPropertyMetadata(new Thickness(0), FrameworkPropertyMetadataOptions.AffectsMeasure));

	/// <summary>
	/// Text alignment within the block: the effective value (local, styled or inherited), or <c>null</c> when it is
	/// unset and Left, so the document default applies.
	/// </summary>
	public TextAlignment? TextAlignment
	{
		get
		{
			var effective = (TextAlignment)GetValue(TextAlignmentProperty)!;
			bool isSet = ReadLocalValue(TextAlignmentProperty) is TextAlignment
				|| effective != System.Windows.TextAlignment.Left;
			return isSet ? effective : (TextAlignment?)null;
		}
		set
		{
			if (value.HasValue)
				SetValue(TextAlignmentProperty, value.Value);
			else
				ClearValue(TextAlignmentProperty);
		}
	}

	/// <summary>Identifies <see cref="TextAlignment"/> (default Left; inherits).</summary>
	public static readonly DependencyProperty TextAlignmentProperty = DependencyProperty.Register(
		nameof(TextAlignment), typeof(TextAlignment), typeof(Block),
		new FrameworkPropertyMetadata(System.Windows.TextAlignment.Left,
			FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure
				| FrameworkPropertyMetadataOptions.AffectsRender));

	/// <summary>Line height in device-independent pixels, or <c>double.NaN</c> to inherit.</summary>
	public double LineHeight { get; set; } = double.NaN;

	/// <summary>
	/// Builds the plain-text representation of this block and appends it to
	/// <paramref name="sb"/>.  Separated by blank lines in a <see cref="FlowDocument"/>.
	/// </summary>
	internal abstract void AppendPlainText(System.Text.StringBuilder sb);

	/// <summary>
	/// Builds the Pango markup fragment for this block and appends it to
	/// <paramref name="sb"/>.
	/// </summary>
	internal abstract void AppendMarkup(System.Text.StringBuilder sb);
}