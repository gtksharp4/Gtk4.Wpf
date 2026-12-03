using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public sealed partial class TextBlock
{
	public static DependencyProperty FontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(FontFamily), typeof(FontFamily), typeof(TextBlock), new PropertyMetadata(FontFamily.XamlAutoFontFamily));

	public static DependencyProperty FontStyleProperty { get; } = DependencyProperty.Register(
		nameof(FontStyle), typeof(FontStyle), typeof(TextBlock), new PropertyMetadata(FontStyle.Normal));

	public static DependencyProperty IsTextSelectionEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextSelectionEnabled), typeof(bool), typeof(TextBlock), new PropertyMetadata(false));

	public static DependencyProperty LineHeightProperty { get; } = DependencyProperty.Register(
		nameof(LineHeight), typeof(double), typeof(TextBlock), new PropertyMetadata(0.0));

	public static DependencyProperty MaxLinesProperty { get; } = DependencyProperty.Register(
		nameof(MaxLines), typeof(int), typeof(TextBlock), new PropertyMetadata(0));

	public static DependencyProperty PaddingProperty { get; } = DependencyProperty.Register(
		nameof(Padding), typeof(Thickness), typeof(TextBlock), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty TextAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(TextAlignment), typeof(TextAlignment), typeof(TextBlock), new PropertyMetadata(TextAlignment.Left));

	public static DependencyProperty TextDecorationsProperty { get; } = DependencyProperty.Register(
		nameof(TextDecorations), typeof(TextDecorations), typeof(TextBlock), new PropertyMetadata(TextDecorations.None));

	public static DependencyProperty TextTrimmingProperty { get; } = DependencyProperty.Register(
		nameof(TextTrimming), typeof(TextTrimming), typeof(TextBlock), new PropertyMetadata(TextTrimming.None));

	public FontFamily FontFamily
	{
		get => (FontFamily)GetValue(FontFamilyProperty);
		set => SetValue(FontFamilyProperty, value);
	}

	public FontStyle FontStyle
	{
		get => (FontStyle)GetValue(FontStyleProperty);
		set => SetValue(FontStyleProperty, value);
	}

	/// <summary>Stored only: GTK selection of text in a label is not exposed.</summary>
	public bool IsTextSelectionEnabled
	{
		get => (bool)GetValue(IsTextSelectionEnabledProperty);
		set => SetValue(IsTextSelectionEnabledProperty, value);
	}

	public double LineHeight
	{
		get => (double)GetValue(LineHeightProperty);
		set => SetValue(LineHeightProperty, value);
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

	public TextDecorations TextDecorations
	{
		get => (TextDecorations)GetValue(TextDecorationsProperty);
		set => SetValue(TextDecorationsProperty, value);
	}

	public TextTrimming TextTrimming
	{
		get => (TextTrimming)GetValue(TextTrimmingProperty);
		set => SetValue(TextTrimmingProperty, value);
	}

	void InitText()
	{
		ThemeResources.Observe(this);
		ApplyForeground((WpfC.TextBlock)Peer);
	}

	void ApplyTextExtras(WpfC.TextBlock peer, DependencyProperty dp, object? value)
	{
		if (dp == FontFamilyProperty) peer.FontFamily = ((FontFamily)value!).ToWpf();
		else if (dp == FontStyleProperty) peer.FontStyle = ((FontStyle)value!).ToWpf();
		else if (dp == TextTrimmingProperty) peer.TextTrimming = ((TextTrimming)value!).ToWpf();
		else if (dp == TextAlignmentProperty) peer.TextAlignment = ((TextAlignment)value!).ToWpf();
		else if (dp == TextDecorationsProperty) peer.TextDecorations = ((TextDecorations)value!).ToWpf();
		else if (dp == LineHeightProperty) peer.LineHeight = (double)value! > 0 ? (double)value! : double.NaN;
		else if (dp == PaddingProperty) peer.Padding = ((Thickness)value!).ToWpf();
	}

	// With no Foreground set the text uses the theme's primary text brush.
	void ApplyForeground(WpfC.TextBlock peer)
	{
		var brush = Foreground;
		if (brush == null && FluentResources.TryGet("TextFillColorPrimaryBrush", ActualTheme, out var fluent))
			brush = (Brush)fluent;
		peer.Foreground = brush.ToWpf();
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme)
	{
		if (!HasLocalValue(ForegroundProperty))
			ApplyForeground((WpfC.TextBlock)Peer);
	}
}
