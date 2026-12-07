using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace Microsoft.UI.Xaml.Controls;

public partial class FontIcon
{
	public static DependencyProperty IsTextScaleFactorEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextScaleFactorEnabled), typeof(bool), typeof(FontIcon), new PropertyMetadata(true));

	public static DependencyProperty MirroredWhenRightToLeftProperty { get; } = DependencyProperty.Register(
		nameof(MirroredWhenRightToLeft), typeof(bool), typeof(FontIcon), new PropertyMetadata(false));

	/// <summary>Stored: the layer reads no system text scale factor, so the glyph size is the font size either way.</summary>
	public bool IsTextScaleFactorEnabled
	{
		get => (bool)GetValue(IsTextScaleFactorEnabledProperty);
		set => SetValue(IsTextScaleFactorEnabledProperty, value);
	}

	/// <summary>Stored only, as on <see cref="AnimatedIcon"/>: the glyph is not mirrored.</summary>
	public bool MirroredWhenRightToLeft
	{
		get => (bool)GetValue(MirroredWhenRightToLeftProperty);
		set => SetValue(MirroredWhenRightToLeftProperty, value);
	}
}

public partial class FontIconSource
{
	public static DependencyProperty FontStyleProperty { get; } = DependencyProperty.Register(
		nameof(FontStyle), typeof(FontStyle), typeof(FontIconSource), new PropertyMetadata(FontStyle.Normal));

	public static DependencyProperty FontWeightProperty { get; } = DependencyProperty.Register(
		nameof(FontWeight), typeof(FontWeight), typeof(FontIconSource), new PropertyMetadata(new FontWeight(400)));

	public static DependencyProperty IsTextScaleFactorEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextScaleFactorEnabled), typeof(bool), typeof(FontIconSource), new PropertyMetadata(true));

	public static DependencyProperty MirroredWhenRightToLeftProperty { get; } = DependencyProperty.Register(
		nameof(MirroredWhenRightToLeft), typeof(bool), typeof(FontIconSource), new PropertyMetadata(false));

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

	/// <summary>Stored, as on <see cref="FontIcon.IsTextScaleFactorEnabled"/>.</summary>
	public bool IsTextScaleFactorEnabled
	{
		get => (bool)GetValue(IsTextScaleFactorEnabledProperty);
		set => SetValue(IsTextScaleFactorEnabledProperty, value);
	}

	/// <summary>Stored only, as on <see cref="FontIcon.MirroredWhenRightToLeft"/>.</summary>
	public bool MirroredWhenRightToLeft
	{
		get => (bool)GetValue(MirroredWhenRightToLeftProperty);
		set => SetValue(MirroredWhenRightToLeftProperty, value);
	}
}

public partial class IconSource
{
	/// <summary>
	/// The icon element this source stands for, a new one at each call with the source's values: a SymbolIcon, FontIcon,
	/// ImageIcon, PathIcon, BitmapIcon or AnimatedIcon. A custom source (a subclass in app code) is not possible here:
	/// the constructor of IconSource is not public, so every source is one of these.
	/// </summary>
	public IconElement CreateIconElement()
	{
		IconElement? icon = this switch
		{
			SymbolIconSource symbol => new SymbolIcon(symbol.Symbol),
			FontIconSource font => new FontIcon
			{
				Glyph = font.Glyph, FontFamily = font.FontFamily, FontSize = font.FontSize, FontStyle = font.FontStyle,
				FontWeight = font.FontWeight, IsTextScaleFactorEnabled = font.IsTextScaleFactorEnabled,
				MirroredWhenRightToLeft = font.MirroredWhenRightToLeft,
			},
#if !GTK4_UWP
			ImageIconSource image => new ImageIcon { Source = image.ImageSource },
#endif
			PathIconSource path => new PathIcon { Data = path.Data },
			BitmapIconSource bitmap => new BitmapIcon { UriSource = bitmap.UriSource, ShowAsMonochrome = bitmap.ShowAsMonochrome },
#if !GTK4_UWP
			AnimatedIconSource animated => new AnimatedIcon
			{
				Source = animated.Source, FallbackIconSource = animated.FallbackIconSource,
				MirroredWhenRightToLeft = animated.MirroredWhenRightToLeft,
			},
#endif
			_ => null,
		};
		if (icon == null)
			throw new global::System.NotSupportedException("The icon source has no icon element.");
		if (Foreground != null)
			icon.Foreground = Foreground;
		return icon;
	}
}
