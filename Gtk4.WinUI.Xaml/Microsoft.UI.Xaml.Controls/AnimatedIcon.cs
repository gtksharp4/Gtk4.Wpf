namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// An icon that plays an animated visual. The animated visual sources (Lottie compositions) need the Composition
/// layer, which is not implemented, so the Source property does not exist and the icon always shows its
/// <see cref="FallbackIconSource"/> (the same fallback the real control shows when it has no Source): a
/// SymbolIconSource or a FontIconSource. An ImageIconSource fallback draws nothing. The State attached property is
/// stored and has no visual effect.
/// </summary>
public partial class AnimatedIcon : IconElement
{
	public AnimatedIcon()
	{
	}

	public static DependencyProperty FallbackIconSourceProperty { get; } = DependencyProperty.Register(
		nameof(FallbackIconSource), typeof(IconSource), typeof(AnimatedIcon), new PropertyMetadata(null!));

	public static DependencyProperty MirroredWhenRightToLeftProperty { get; } = DependencyProperty.Register(
		nameof(MirroredWhenRightToLeft), typeof(bool), typeof(AnimatedIcon), new PropertyMetadata(false));

	public static DependencyProperty StateProperty { get; } = DependencyProperty.RegisterAttached(
		"State", typeof(string), typeof(AnimatedIcon), new PropertyMetadata(string.Empty, OnStateChanged));

	public IconSource FallbackIconSource
	{
		get => (IconSource)GetValue(FallbackIconSourceProperty);
		set => SetValue(FallbackIconSourceProperty, value);
	}

	/// <summary>Stored only: the icon is not mirrored.</summary>
	public bool MirroredWhenRightToLeft
	{
		get => (bool)GetValue(MirroredWhenRightToLeftProperty);
		set => SetValue(MirroredWhenRightToLeftProperty, value);
	}

	public static string GetState(DependencyObject @object) => (string)@object.GetValue(StateProperty);

	public static void SetState(DependencyObject @object, string value) =>
		@object.SetValue(StateProperty, value ?? string.Empty);

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplySourcePeer(dp);
		if (dp != FallbackIconSourceProperty || SourceLoaded)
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
		if (value is IconSource { Foreground: { } brush })
			peer.Foreground = brush.ToWpf();
	}
}
