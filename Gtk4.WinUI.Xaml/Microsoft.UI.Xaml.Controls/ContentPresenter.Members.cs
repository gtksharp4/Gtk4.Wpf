using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The font family, style and stretch reach the text the presenter shows. The other text properties are stored
/// and bindable like WinUI's: the engine's own presenter shows text content and has no line height, line limit,
/// tracking, line box or text scaling control, as on <see cref="TextWrapping"/>.
/// </summary>
public partial class ContentPresenter
{
	public static DependencyProperty FontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(FontFamily), typeof(FontFamily), typeof(ContentPresenter),
		new PropertyMetadata(FontFamily.XamlAutoFontFamily));

	public static DependencyProperty FontStyleProperty { get; } = DependencyProperty.Register(
		nameof(FontStyle), typeof(FontStyle), typeof(ContentPresenter), new PropertyMetadata(FontStyle.Normal));

	public static DependencyProperty FontStretchProperty { get; } = DependencyProperty.Register(
		nameof(FontStretch), typeof(FontStretch), typeof(ContentPresenter), new PropertyMetadata(FontStretch.Undefined));

	public static DependencyProperty CharacterSpacingProperty { get; } = DependencyProperty.Register(
		nameof(CharacterSpacing), typeof(int), typeof(ContentPresenter), new PropertyMetadata(0));

	public static DependencyProperty IsTextScaleFactorEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextScaleFactorEnabled), typeof(bool), typeof(ContentPresenter), new PropertyMetadata(true));

	public static DependencyProperty LineHeightProperty { get; } = DependencyProperty.Register(
		nameof(LineHeight), typeof(double), typeof(ContentPresenter), new PropertyMetadata(0.0));

	public static DependencyProperty MaxLinesProperty { get; } = DependencyProperty.Register(
		nameof(MaxLines), typeof(int), typeof(ContentPresenter), new PropertyMetadata(0));

	public static DependencyProperty LineStackingStrategyProperty { get; } = DependencyProperty.Register(
		nameof(LineStackingStrategy), typeof(LineStackingStrategy), typeof(ContentPresenter),
		new PropertyMetadata(LineStackingStrategy.MaxHeight));

	public static DependencyProperty TextLineBoundsProperty { get; } = DependencyProperty.Register(
		nameof(TextLineBounds), typeof(TextLineBounds), typeof(ContentPresenter),
		new PropertyMetadata(TextLineBounds.Full));

	public static DependencyProperty OpticalMarginAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(OpticalMarginAlignment), typeof(OpticalMarginAlignment), typeof(ContentPresenter),
		new PropertyMetadata(OpticalMarginAlignment.None));

	public static DependencyProperty BackgroundSizingProperty { get; } = DependencyProperty.Register(
		nameof(BackgroundSizing), typeof(BackgroundSizing), typeof(ContentPresenter),
		new PropertyMetadata(BackgroundSizing.InnerBorderEdge));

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

	public FontStretch FontStretch
	{
		get => (FontStretch)GetValue(FontStretchProperty);
		set => SetValue(FontStretchProperty, value);
	}

	public int CharacterSpacing
	{
		get => (int)GetValue(CharacterSpacingProperty);
		set => SetValue(CharacterSpacingProperty, value);
	}

	public bool IsTextScaleFactorEnabled
	{
		get => (bool)GetValue(IsTextScaleFactorEnabledProperty);
		set => SetValue(IsTextScaleFactorEnabledProperty, value);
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

	public LineStackingStrategy LineStackingStrategy
	{
		get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
		set => SetValue(LineStackingStrategyProperty, value);
	}

	public TextLineBounds TextLineBounds
	{
		get => (TextLineBounds)GetValue(TextLineBoundsProperty);
		set => SetValue(TextLineBoundsProperty, value);
	}

	public OpticalMarginAlignment OpticalMarginAlignment
	{
		get => (OpticalMarginAlignment)GetValue(OpticalMarginAlignmentProperty);
		set => SetValue(OpticalMarginAlignmentProperty, value);
	}

	/// <summary>Stored, as on <see cref="Border"/>: the background is painted to the outer edge of the border.</summary>
	public BackgroundSizing BackgroundSizing
	{
		get => (BackgroundSizing)GetValue(BackgroundSizingProperty);
		set => SetValue(BackgroundSizingProperty, value);
	}

	void ApplyMembersToPeer(DependencyProperty dp, object? value)
	{
		var peer = (WpfC.ContentControl)Peer;
		if (dp == FontFamilyProperty) peer.FontFamily = ((FontFamily)value!).ToWpf();
		else if (dp == FontStyleProperty) peer.FontStyle = ((FontStyle)value!).ToWpf();
		else if (dp == FontStretchProperty)
		{
			if (((FontStretch)value!).ToWpf() is { } stretch) peer.FontStretch = stretch;
			else peer.ClearValue(WpfC.Control.FontStretchProperty);
		}
	}
}
