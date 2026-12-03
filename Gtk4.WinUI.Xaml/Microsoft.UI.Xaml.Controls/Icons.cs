using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The base of the icons: a glyph drawn as text with the Foreground brush.</summary>
public class IconElement : FrameworkElement
{
	internal IconElement()
	{
		ThemeResources.Observe(this);
		ApplyForeground();
	}

	public static DependencyProperty ForegroundProperty { get; } = DependencyProperty.Register(
		nameof(Foreground), typeof(Brush), typeof(IconElement), new PropertyMetadata(null!));

	public Brush Foreground
	{
		get => (Brush)GetValue(ForegroundProperty);
		set => SetValue(ForegroundProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.TextBlock
	{
		FontFamily = new System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
		FontSize = 20,
		HorizontalAlignment = Wpf.HorizontalAlignment.Center,
		VerticalAlignment = Wpf.VerticalAlignment.Center,
	};

	internal WpfC.TextBlock TextPeer => (WpfC.TextBlock)Peer;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ForegroundProperty) ApplyForeground();
	}

	void ApplyForeground()
	{
		var brush = Foreground;
		if (brush == null && FluentResources.TryGet("TextFillColorPrimaryBrush", ActualTheme, out var fluent))
			brush = (Brush)fluent;
		TextPeer.Foreground = brush.ToWpf();
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme)
	{
		if (!HasLocalValue(ForegroundProperty))
			ApplyForeground();
	}
}

/// <summary>
/// A glyph of an icon font. The default font is Segoe Fluent Icons (Segoe MDL2 Assets), which exists on Windows only:
/// elsewhere the glyph shows only when the app names an installed icon font.
/// </summary>
public sealed class FontIcon : IconElement
{
	public FontIcon()
	{
	}

	public static DependencyProperty FontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(FontFamily), typeof(FontFamily), typeof(FontIcon),
		new PropertyMetadata(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets")));

	public static DependencyProperty FontSizeProperty { get; } = DependencyProperty.Register(
		nameof(FontSize), typeof(double), typeof(FontIcon), new PropertyMetadata(20.0));

	public static DependencyProperty FontStyleProperty { get; } = DependencyProperty.Register(
		nameof(FontStyle), typeof(FontStyle), typeof(FontIcon), new PropertyMetadata(FontStyle.Normal));

	public static DependencyProperty FontWeightProperty { get; } = DependencyProperty.Register(
		nameof(FontWeight), typeof(FontWeight), typeof(FontIcon), new PropertyMetadata(new FontWeight(400)));

	public static DependencyProperty GlyphProperty { get; } = DependencyProperty.Register(
		nameof(Glyph), typeof(string), typeof(FontIcon), new PropertyMetadata(string.Empty));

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

	public string Glyph
	{
		get => (string)GetValue(GlyphProperty);
		set => SetValue(GlyphProperty, value ?? string.Empty);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = TextPeer;
		if (dp == FontFamilyProperty) peer.FontFamily = ((FontFamily)value!).ToWpf();
		else if (dp == FontSizeProperty) peer.FontSize = (double)value!;
		else if (dp == FontStyleProperty) peer.FontStyle = ((FontStyle)value!).ToWpf();
		else if (dp == FontWeightProperty) peer.FontWeight = ((FontWeight)value!).ToWpf();
		else if (dp == GlyphProperty) peer.Text = (string)value!;
	}
}

/// <summary>A glyph of the Segoe icon font named by <see cref="Controls.Symbol"/>.</summary>
public sealed class SymbolIcon : IconElement
{
	public SymbolIcon()
	{
	}

	public SymbolIcon(Symbol symbol)
	{
		Symbol = symbol;
	}

	public static DependencyProperty SymbolProperty { get; } = DependencyProperty.Register(
		nameof(Symbol), typeof(Symbol), typeof(SymbolIcon), new PropertyMetadata(Symbol.Previous));

	public Symbol Symbol
	{
		get => (Symbol)GetValue(SymbolProperty);
		set => SetValue(SymbolProperty, value);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == SymbolProperty)
			TextPeer.Text = ((char)(int)(Symbol)value!).ToString();
	}
}

public sealed class SymbolIconSource : IconSource
{
	public SymbolIconSource()
	{
	}

	public static DependencyProperty SymbolProperty { get; } = DependencyProperty.Register(
		nameof(Symbol), typeof(Symbol), typeof(SymbolIconSource), new PropertyMetadata(Symbol.Previous));

	public Symbol Symbol
	{
		get => (Symbol)GetValue(SymbolProperty);
		set => SetValue(SymbolProperty, value);
	}
}

public sealed class FontIconSource : IconSource
{
	public FontIconSource()
	{
	}

	public static DependencyProperty FontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(FontFamily), typeof(FontFamily), typeof(FontIconSource),
		new PropertyMetadata(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets")));

	public static DependencyProperty FontSizeProperty { get; } = DependencyProperty.Register(
		nameof(FontSize), typeof(double), typeof(FontIconSource), new PropertyMetadata(20.0));

	public static DependencyProperty GlyphProperty { get; } = DependencyProperty.Register(
		nameof(Glyph), typeof(string), typeof(FontIconSource), new PropertyMetadata(string.Empty));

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

	public string Glyph
	{
		get => (string)GetValue(GlyphProperty);
		set => SetValue(GlyphProperty, value ?? string.Empty);
	}
}
