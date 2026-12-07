using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Read-only formatted text made of paragraphs. On the GTK engine the paragraphs are drawn as one text block with a
/// line break between them; inline images and containers are not supported.
/// </summary>
[Markup.ContentProperty(Name = "Blocks")]
public sealed partial class RichTextBlock : FrameworkElement
{
	public RichTextBlock()
	{
		Blocks = new BlockCollection(
			(i, block) => { if (block is Paragraph p) p.Host = Sync; Sync(); },
			(i, block) => { if (block is Paragraph p) p.Host = null; Sync(); });
		ApplyForeground();
		InitTextMembers();
	}

	public static DependencyProperty FontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(FontFamily), typeof(FontFamily), typeof(RichTextBlock), new PropertyMetadata(FontFamily.XamlAutoFontFamily));

	public static DependencyProperty FontSizeProperty { get; } = DependencyProperty.Register(
		nameof(FontSize), typeof(double), typeof(RichTextBlock), new PropertyMetadata(14.0));

	public static DependencyProperty FontStyleProperty { get; } = DependencyProperty.Register(
		nameof(FontStyle), typeof(FontStyle), typeof(RichTextBlock), new PropertyMetadata(FontStyle.Normal));

	public static DependencyProperty FontWeightProperty { get; } = DependencyProperty.Register(
		nameof(FontWeight), typeof(FontWeight), typeof(RichTextBlock), new PropertyMetadata(new FontWeight(400)));

	public static DependencyProperty ForegroundProperty { get; } = DependencyProperty.Register(
		nameof(Foreground), typeof(Brush), typeof(RichTextBlock), new PropertyMetadata(null!));

	public static DependencyProperty IsTextSelectionEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextSelectionEnabled), typeof(bool), typeof(RichTextBlock), new PropertyMetadata(true));

	public static DependencyProperty MaxLinesProperty { get; } = DependencyProperty.Register(
		nameof(MaxLines), typeof(int), typeof(RichTextBlock), new PropertyMetadata(0));

	public static DependencyProperty PaddingProperty { get; } = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(RichTextBlock), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty TextAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(TextAlignment), typeof(TextAlignment), typeof(RichTextBlock), new PropertyMetadata(TextAlignment.Left));

	public static DependencyProperty TextTrimmingProperty { get; } = DependencyProperty.Register(
		nameof(TextTrimming), typeof(TextTrimming), typeof(RichTextBlock), new PropertyMetadata(TextTrimming.None));

	public static DependencyProperty TextWrappingProperty { get; } = DependencyProperty.Register(
		nameof(TextWrapping), typeof(TextWrapping), typeof(RichTextBlock), new PropertyMetadata(TextWrapping.Wrap));

	public BlockCollection Blocks { get; }

	public FontFamily FontFamily
	{
		get => (FontFamily)GetValue(FontFamilyProperty);
		set => SetValue(FontFamilyProperty, value);
	}

	public double FontSize
	{
		get => (double)GetValue(FontSizeProperty);
		set => SetValue(FontSizeProperty, value);
	}

	public FontStyle FontStyle
	{
		get => (FontStyle)GetValue(FontStyleProperty);
		set => SetValue(FontStyleProperty, value);
	}

	public FontWeight FontWeight
	{
		get => (FontWeight)GetValue(FontWeightProperty);
		set => SetValue(FontWeightProperty, value);
	}

	public Brush Foreground
	{
		get => (Brush)GetValue(ForegroundProperty);
		set => SetValue(ForegroundProperty, value);
	}

	/// <summary>Stored only: GTK selection of text in a label is not exposed.</summary>
	public bool IsTextSelectionEnabled
	{
		get => (bool)GetValue(IsTextSelectionEnabledProperty);
		set => SetValue(IsTextSelectionEnabledProperty, value);
	}

	public int MaxLines
	{
		get => (int)GetValue(MaxLinesProperty);
		set => SetValue(MaxLinesProperty, value);
	}

	public Thickness Padding
	{
		get => (Thickness)GetValue(PaddingProperty);
		set => SetValue(PaddingProperty, value);
	}

	public TextAlignment TextAlignment
	{
		get => (TextAlignment)GetValue(TextAlignmentProperty);
		set => SetValue(TextAlignmentProperty, value);
	}

	public TextTrimming TextTrimming
	{
		get => (TextTrimming)GetValue(TextTrimmingProperty);
		set => SetValue(TextTrimmingProperty, value);
	}

	public TextWrapping TextWrapping
	{
		get => (TextWrapping)GetValue(TextWrappingProperty);
		set => SetValue(TextWrappingProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.TextBlock { TextWrapping = Wpf.TextWrapping.Wrap };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyMemberToPeer(dp, value);
		ApplyTextMembersToPeer(dp, value);
		var peer = (WpfC.TextBlock)Peer;
		if (dp == FontFamilyProperty) peer.FontFamily = ((FontFamily)value!).ToWpf();
		else if (dp == FontSizeProperty)
		{
			peer.FontSize = (double)value!;
			if (Blocks.Count > 0)
				Sync(); // the character spacing of the inlines is a part of the font size
		}
		else if (dp == FontStyleProperty) peer.FontStyle = ((FontStyle)value!).ToWpf();
		else if (dp == FontWeightProperty) peer.FontWeight = ((FontWeight)value!).ToWpf();
		else if (dp == ForegroundProperty) ApplyForeground();
		else if (dp == PaddingProperty) peer.Padding = ((Thickness)value!).ToWpf();
		else if (dp == TextAlignmentProperty) peer.TextAlignment = ((TextAlignment)value!).ToWpf();
		else if (dp == TextTrimmingProperty) peer.TextTrimming = ((TextTrimming)value!).ToWpf();
		else if (dp == TextWrappingProperty) peer.TextWrapping = ((TextWrapping)value!).ToWpf();
		else if (TypographyBridge.IsTypography(dp)) ApplyTypography(peer);
	}

	void Sync()
	{
		OnContentChanged();
		var peer = (WpfC.TextBlock)Peer;
		peer.Inlines.Clear();
		bool first = true;
		int highlightOffset = 0;
		foreach (var block in Blocks)
		{
			if (block is not Paragraph paragraph)
				continue;
			if (!first)
			{
				peer.Inlines.Add(new WpfD.LineBreak());
				highlightOffset++;
			}
			first = false;
			var span = new WpfD.Span();
			paragraph.ApplyTextProperties(span);
			foreach (var inline in paragraph.Inlines)
				span.Inlines.Add(inline.CreatePeerInline());
			highlightOffset = ApplyHighlighters(span, highlightOffset);
			peer.Inlines.Add(span);
		}
	}

	void ApplyForeground()
	{
		var brush = Foreground;
		if (brush == null) ApplyInheritedForeground();
		else ((WpfC.TextBlock)Peer).Foreground = brush.ToWpf();
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme)
	{
		if (!HasLocalValue(ForegroundProperty))
			ApplyForeground();
	}
}
