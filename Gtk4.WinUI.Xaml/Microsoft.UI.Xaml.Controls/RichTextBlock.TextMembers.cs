using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using global::Windows.Foundation;
using global::Windows.UI.Text;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// CharacterSpacing, FontStretch, HorizontalTextAlignment, LineHeight, TextDecorations, TextReadingOrder, IsTextTrimmed
/// and the other styling members of the RichTextBlock (the same as those of the <see cref="TextBlock"/>: they act on
/// all the paragraphs, which the engine draws as one label). LineHeight and TextIndent are stored: a GTK label has no
/// line-box or first-line indent control.
/// </summary>
public sealed partial class RichTextBlock
{
	ContextMenuOpeningEventHandler? _contextMenuOpening;
	TypedEventHandler<RichTextBlock, IsTextTrimmedChangedEventArgs>? _isTextTrimmedChanged;

	public static DependencyProperty CharacterSpacingProperty { get; } = DependencyProperty.Register(
		nameof(CharacterSpacing), typeof(int), typeof(RichTextBlock), new PropertyMetadata(0));

	public static DependencyProperty FontStretchProperty { get; } = DependencyProperty.Register(
		nameof(FontStretch), typeof(FontStretch), typeof(RichTextBlock), new PropertyMetadata(FontStretch.Normal));

	public static DependencyProperty HorizontalTextAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalTextAlignment), typeof(TextAlignment), typeof(RichTextBlock),
		new PropertyMetadata(TextAlignment.Left));

	public static DependencyProperty IsColorFontEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsColorFontEnabled), typeof(bool), typeof(RichTextBlock), new PropertyMetadata(true));

	public static DependencyProperty IsTextScaleFactorEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextScaleFactorEnabled), typeof(bool), typeof(RichTextBlock), new PropertyMetadata(true));

	public static DependencyProperty IsTextTrimmedProperty { get; } = DependencyProperty.Register(
		nameof(IsTextTrimmed), typeof(bool), typeof(RichTextBlock), new PropertyMetadata(false));

	public static DependencyProperty LineHeightProperty { get; } = DependencyProperty.Register(
		nameof(LineHeight), typeof(double), typeof(RichTextBlock), new PropertyMetadata(0.0));

	public static DependencyProperty SelectionFlyoutProperty { get; } = DependencyProperty.Register(
		nameof(SelectionFlyout), typeof(FlyoutBase), typeof(RichTextBlock), new PropertyMetadata(null!));

	public static DependencyProperty SelectionHighlightColorProperty { get; } = DependencyProperty.Register(
		nameof(SelectionHighlightColor), typeof(SolidColorBrush), typeof(RichTextBlock), new PropertyMetadata(null!));

	public static DependencyProperty TextDecorationsProperty { get; } = DependencyProperty.Register(
		nameof(TextDecorations), typeof(TextDecorations), typeof(RichTextBlock),
		new PropertyMetadata(TextDecorations.None));

	public static DependencyProperty TextIndentProperty { get; } = DependencyProperty.Register(
		nameof(TextIndent), typeof(double), typeof(RichTextBlock), new PropertyMetadata(0.0));

	public static DependencyProperty TextReadingOrderProperty { get; } = DependencyProperty.Register(
		nameof(TextReadingOrder), typeof(TextReadingOrder), typeof(RichTextBlock),
		new PropertyMetadata(TextReadingOrder.Default));

	/// <summary>Extra space after each character, in thousandths of an em (the size of the font).</summary>
	public int CharacterSpacing
	{
		get => (int)GetValue(CharacterSpacingProperty);
		set => SetValue(CharacterSpacingProperty, value);
	}

	/// <summary>The width of the font face; Normal and Undefined leave the face alone.</summary>
	public FontStretch FontStretch
	{
		get => (FontStretch)GetValue(FontStretchProperty);
		set => SetValue(FontStretchProperty, value);
	}

	/// <summary>The same setting as <see cref="TextAlignment"/>: setting one sets the other.</summary>
	public TextAlignment HorizontalTextAlignment
	{
		get => (TextAlignment)GetValue(HorizontalTextAlignmentProperty);
		set => SetValue(HorizontalTextAlignmentProperty, value);
	}

	/// <summary>Stored only: Pango draws colour glyphs when the font has them and has no switch against it.</summary>
	public bool IsColorFontEnabled
	{
		get => (bool)GetValue(IsColorFontEnabledProperty);
		set => SetValue(IsColorFontEnabledProperty, value);
	}

	/// <summary>Stored only: the layer has no system text scale factor (it is always 1).</summary>
	public bool IsTextScaleFactorEnabled
	{
		get => (bool)GetValue(IsTextScaleFactorEnabledProperty);
		set => SetValue(IsTextScaleFactorEnabledProperty, value);
	}

	/// <summary>
	/// True while <see cref="TextTrimming"/> cuts the text with an ellipsis at the current size, as the GTK label reports it
	/// after layout (see <c>TextBlock.IsTextTrimmed</c>: a wrapping label is never reported as trimmed).
	/// </summary>
	public bool IsTextTrimmed => (bool)GetValue(IsTextTrimmedProperty);

	/// <summary>Stored only: the engine's labels have no line-box control (see <c>TextBlock.LineHeight</c>).</summary>
	public double LineHeight
	{
		get => (double)GetValue(LineHeightProperty);
		set => SetValue(LineHeightProperty, value);
	}

	/// <summary>Stored only: the real control shows it when text is selected by touch, which the layer has no input for.</summary>
	public FlyoutBase SelectionFlyout
	{
		get => (FlyoutBase)GetValue(SelectionFlyoutProperty);
		set => SetValue(SelectionFlyoutProperty, value);
	}

	/// <summary>Stored only: the selection of a RichTextBlock is a model that is not drawn.</summary>
	public SolidColorBrush SelectionHighlightColor
	{
		get => (SolidColorBrush)GetValue(SelectionHighlightColorProperty);
		set => SetValue(SelectionHighlightColorProperty, value);
	}

	public TextDecorations TextDecorations
	{
		get => (TextDecorations)GetValue(TextDecorationsProperty);
		set => SetValue(TextDecorationsProperty, value);
	}

	/// <summary>Stored only: a GTK label has no first-line indent (see <c>Paragraph.TextIndent</c>).</summary>
	public double TextIndent
	{
		get => (double)GetValue(TextIndentProperty);
		set => SetValue(TextIndentProperty, value);
	}

	/// <summary>DetectFromContent leaves the direction of the text to its first strong character; the others follow FlowDirection.</summary>
	public TextReadingOrder TextReadingOrder
	{
		get => (TextReadingOrder)GetValue(TextReadingOrderProperty);
		set => SetValue(TextReadingOrderProperty, value);
	}

	/// <summary>The distance from the top of the block to the baseline of its first line; 0 until the block has a layout.</summary>
	public double BaselineOffset => ((WpfC.TextBlock)Peer).TryGetFirstBaseline(out double baseline) ? baseline : 0;

	public event ContextMenuOpeningEventHandler ContextMenuOpening
	{
		add => _contextMenuOpening += value;
		remove => _contextMenuOpening -= value;
	}

	public event TypedEventHandler<RichTextBlock, IsTextTrimmedChangedEventArgs> IsTextTrimmedChanged
	{
		add => _isTextTrimmedChanged += value;
		remove => _isTextTrimmedChanged -= value;
	}

	void InitTextMembers()
	{
		var peer = (WpfC.TextBlock)Peer;
		peer.IsTrimmedChanged += (s, e) =>
		{
			SetValue(IsTextTrimmedProperty, peer.IsTrimmed);
			_isTextTrimmedChanged?.Invoke(this, new IsTextTrimmedChangedEventArgs());
		};
		peer.ContextMenuOpening += (s, e) =>
		{
			if (_contextMenuOpening == null || !ReferenceEquals(e.OriginalSource, peer))
				return;
			var args = new ContextMenuEventArgs(e.CursorLeft, e.CursorTop) { OriginalSource = this };
			_contextMenuOpening(this, args);
			if (args.Handled)
				e.Handled = true;
		};
	}

	void ApplyTextMembersToPeer(DependencyProperty dp, object? value)
	{
		var peer = (WpfC.TextBlock)Peer;
		if (dp == CharacterSpacingProperty || dp == FontStretchProperty || dp == FontSizeProperty)
		{
			double size = dp == FontSizeProperty ? (double)value! : peer.FontSize;
			peer.SpanExtras = TextSpanExtras.Build(
				dp == CharacterSpacingProperty ? (int)value! : CharacterSpacing,
				dp == FontStretchProperty ? (FontStretch)value! : FontStretch, size);
		}
		else if (dp == TextReadingOrderProperty)
			peer.DetectDirectionFromContent = (TextReadingOrder)value! == TextReadingOrder.DetectFromContent;
		else if (dp == TextDecorationsProperty) peer.TextDecorations = ((TextDecorations)value!).ToWpf();
		else if (dp == LineHeightProperty) peer.LineHeight = (double)value! > 0 ? (double)value! : double.NaN;
		else if (dp == TextAlignmentProperty && HorizontalTextAlignment != (TextAlignment)value!)
			HorizontalTextAlignment = (TextAlignment)value!;
		else if (dp == HorizontalTextAlignmentProperty && TextAlignment != (TextAlignment)value!)
			TextAlignment = (TextAlignment)value!;
	}
}

public sealed partial class RichTextBlockOverflow
{
	TypedEventHandler<RichTextBlockOverflow, IsTextTrimmedChangedEventArgs>? _isTextTrimmedChanged;

	/// <summary>The overflow never receives text, so its baseline offset is 0.</summary>
	public double BaselineOffset => 0;

	/// <summary>
	/// The start of the text of the overflow: the layer never flows text into it, so the content is empty and starts
	/// (and <see cref="ContentEnd"/> ends) at the end of the text of the source block.
	/// </summary>
	public TextPointer ContentStart => ContentSource?.ContentEnd!;

	public TextPointer ContentEnd => ContentSource?.ContentEnd!;

	/// <summary>The overflow holds no text, so no character is at a point: always null.</summary>
	public TextPointer GetPositionFromPoint(Point point) => null!;

	/// <summary>Raised when IsTextTrimmed changes; it never does, as the overflow holds no text.</summary>
	public event TypedEventHandler<RichTextBlockOverflow, IsTextTrimmedChangedEventArgs> IsTextTrimmedChanged
	{
		add => _isTextTrimmedChanged += value;
		remove => _isTextTrimmedChanged -= value;
	}
}
