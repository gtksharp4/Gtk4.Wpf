using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using global::Windows.UI.Text;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// CharacterSpacing, FontStretch, HorizontalTextAlignment, TextReadingOrder, the highlighters and the members the
/// engine cannot give behaviour to. CharacterSpacing and FontStretch are drawn as Pango span attributes over all the
/// text: the spacing is a part of the font size (so it follows FontSize) and a stretch needs a font that has a face
/// of that width.
/// </summary>
public sealed partial class TextBlock
{
	ContextMenuOpeningEventHandler? _contextMenuOpening;
	TextHighlighterCollection? _highlighters;
	bool _highlightsApplied;

	public static DependencyProperty CharacterSpacingProperty { get; } = DependencyProperty.Register(
		nameof(CharacterSpacing), typeof(int), typeof(TextBlock), new PropertyMetadata(0));

	public static DependencyProperty FontStretchProperty { get; } = DependencyProperty.Register(
		nameof(FontStretch), typeof(FontStretch), typeof(TextBlock), new PropertyMetadata(FontStretch.Normal));

	public static DependencyProperty HorizontalTextAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalTextAlignment), typeof(TextAlignment), typeof(TextBlock), new PropertyMetadata(TextAlignment.Left));

	public static DependencyProperty IsColorFontEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsColorFontEnabled), typeof(bool), typeof(TextBlock), new PropertyMetadata(true));

	public static DependencyProperty IsTextScaleFactorEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextScaleFactorEnabled), typeof(bool), typeof(TextBlock), new PropertyMetadata(true));

	public static DependencyProperty SelectionFlyoutProperty { get; } = DependencyProperty.Register(
		nameof(SelectionFlyout), typeof(FlyoutBase), typeof(TextBlock), new PropertyMetadata(null!));

	public static DependencyProperty SelectionHighlightColorProperty { get; } = DependencyProperty.Register(
		nameof(SelectionHighlightColor), typeof(SolidColorBrush), typeof(TextBlock), new PropertyMetadata(null!));

	public static DependencyProperty TextReadingOrderProperty { get; } = DependencyProperty.Register(
		nameof(TextReadingOrder), typeof(TextReadingOrder), typeof(TextBlock),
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

	/// <summary>Stored only: the real control shows it when text is selected by touch, which the layer has no input for.</summary>
	public FlyoutBase SelectionFlyout
	{
		get => (FlyoutBase)GetValue(SelectionFlyoutProperty);
		set => SetValue(SelectionFlyoutProperty, value);
	}

	/// <summary>Stored only: the selection of a TextBlock is a model that is not drawn (see the selection members).</summary>
	public SolidColorBrush SelectionHighlightColor
	{
		get => (SolidColorBrush)GetValue(SelectionHighlightColorProperty);
		set => SetValue(SelectionHighlightColorProperty, value);
	}

	/// <summary>
	/// DetectFromContent leaves the direction of the text to its first strong character; Default and UseFlowDirection
	/// follow <c>FlowDirection</c>.
	/// </summary>
	public TextReadingOrder TextReadingOrder
	{
		get => (TextReadingOrder)GetValue(TextReadingOrderProperty);
		set => SetValue(TextReadingOrderProperty, value);
	}

	/// <summary>The distance from the top of the block to the baseline of its first line; 0 until the block has a layout.</summary>
	public double BaselineOffset => ((WpfC.TextBlock)Peer).TryGetFirstBaseline(out double baseline) ? baseline : 0;

	/// <summary>
	/// Highlighters that paint a background (and foreground) behind ranges of the text, by character index. A highlighter
	/// that is changed after it was added is applied again.
	/// </summary>
	public IList<TextHighlighter> TextHighlighters => _highlighters ??= new TextHighlighterCollection(RefreshHighlights);

	/// <summary>Raised when the context menu is about to open at the pointer; Handled keeps it from opening.</summary>
	public event ContextMenuOpeningEventHandler ContextMenuOpening
	{
		add => _contextMenuOpening += value;
		remove => _contextMenuOpening -= value;
	}

	void InitMembers()
	{
		var peer = (WpfC.TextBlock)Peer;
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

	void ApplyMembersToPeer(DependencyProperty dp, object? value)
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
		else if (dp == TextAlignmentProperty && HorizontalTextAlignment != (TextAlignment)value!)
			HorizontalTextAlignment = (TextAlignment)value!;
		else if (dp == HorizontalTextAlignmentProperty && TextAlignment != (TextAlignment)value!)
			TextAlignment = (TextAlignment)value!;
	}

	// The peer shows the inlines again with the highlighted parts split off.
	void RefreshHighlights()
	{
		bool any = _highlighters != null && _highlighters.Count > 0;
		if (!any && !_highlightsApplied)
			return;
		_highlightsApplied = any;
		var peer = (WpfC.TextBlock)Peer;
		bool was = _syncing;
		_syncing = true;
		try
		{
			peer.Inlines.Clear();
			if (any)
			{
				var span = new WpfD.Span();
				foreach (var inline in Inlines)
					span.Inlines.Add(inline.CreatePeerInline());
				new HighlightPainter(_highlighters!).Apply(span, 0);
				peer.Inlines.Add(span);
			}
			else
			{
				foreach (var inline in Inlines)
					peer.Inlines.Add(inline.CreatePeerInline());
			}
		}
		finally { _syncing = was; }
		OnContentChanged();
	}
}
