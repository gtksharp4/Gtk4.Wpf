using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

public class IconSource : DependencyObject
{
	internal IconSource()
	{
	}

	public static DependencyProperty ForegroundProperty { get; } = DependencyProperty.Register(
		nameof(Foreground), typeof(Brush), typeof(IconSource), new PropertyMetadata(null!));

	public Brush Foreground
	{
		get => (Brush)GetValue(ForegroundProperty);
		set => SetValue(ForegroundProperty, value);
	}
}

public class ImageIconSource : IconSource
{
	public ImageIconSource()
	{
	}

	public static DependencyProperty ImageSourceProperty { get; } = DependencyProperty.Register(
		nameof(ImageSource), typeof(ImageSource), typeof(ImageIconSource), new PropertyMetadata(null!));

	public ImageSource ImageSource
	{
		get => (ImageSource)GetValue(ImageSourceProperty);
		set => SetValue(ImageSourceProperty, value);
	}
}

/// <summary>The Fluent theme colours, brushes and fonts as theme dictionaries; the layer's controls carry their own styling.</summary>
public sealed class XamlControlsResources : ResourceDictionary
{
	public XamlControlsResources()
	{
		FluentResources.Populate(this);
	}

	public bool UseCompactResources { get; set; }
}
