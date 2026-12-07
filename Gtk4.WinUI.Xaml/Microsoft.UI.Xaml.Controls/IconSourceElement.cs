namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// An icon element that draws an <see cref="IconSource"/>. SymbolIconSource and FontIconSource are drawn, with the
/// source's Foreground; an AnimatedIconSource draws its FallbackIconSource. ImageIconSource, BitmapIconSource and
/// PathIconSource draw nothing (this element is a glyph; use <see cref="ImageIcon"/>, <see cref="BitmapIcon"/> or
/// PathIcon for those). The source is read when it is assigned: later changes to its properties are not
/// followed, assign it again.
/// </summary>
public class IconSourceElement : IconElement
{
	public IconSourceElement()
	{
	}

	public static DependencyProperty IconSourceProperty { get; } = DependencyProperty.Register(
		nameof(IconSource), typeof(IconSource), typeof(IconSourceElement), new PropertyMetadata(null!));

	public IconSource IconSource
	{
		get => (IconSource)GetValue(IconSourceProperty);
		set => SetValue(IconSourceProperty, value);
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp != IconSourceProperty)
			return;
		var source = value as IconSource;
#if !GTK4_UWP
		if (source is AnimatedIconSource animated)
			source = animated.FallbackIconSource;
#endif
		var peer = TextPeer;
		// Back to the glyph defaults, so a previous source leaves nothing behind.
		peer.FontFamily = new global::System.Windows.Media.FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
		peer.FontSize = 20;
		switch (source)
		{
			case SymbolIconSource symbol:
				peer.Text = ((char)(int)symbol.Symbol).ToString();
				break;
			case FontIconSource font:
				peer.Text = font.Glyph;
				peer.FontFamily = font.FontFamily.ToWpf();
				peer.FontSize = font.FontSize;
				break;
			default:
				peer.Text = string.Empty;
				break;
		}
		if (HasLocalValue(ForegroundProperty))
			peer.Foreground = Foreground.ToWpf();
		else if (source?.Foreground != null)
			peer.Foreground = source.Foreground.ToWpf();
		else
			ApplyInheritedForeground();
	}
}
