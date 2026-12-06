namespace Microsoft.UI.Xaml.Controls;

/// <summary>An icon element that draws an <see cref="IconSource"/>: a Symbol or Font source (an image source draws nothing).</summary>
public sealed class IconSourceElement : IconElement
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
		var peer = TextPeer;
		switch (value)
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
	}
}
