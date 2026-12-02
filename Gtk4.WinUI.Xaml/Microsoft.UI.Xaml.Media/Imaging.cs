using System;

namespace Microsoft.UI.Xaml.Media.Imaging;

public class BitmapSource : ImageSource
{
	protected BitmapSource()
	{
	}
}

public sealed class BitmapImage : BitmapSource
{
	public BitmapImage()
	{
	}

	public BitmapImage(Uri uriSource)
	{
		UriSource = uriSource;
	}

	public static DependencyProperty UriSourceProperty { get; } = DependencyProperty.Register(
		nameof(UriSource), typeof(Uri), typeof(BitmapImage), new PropertyMetadata(null!));

	public Uri UriSource
	{
		get => (Uri)GetValue(UriSourceProperty);
		set => SetValue(UriSourceProperty, value);
	}
}
