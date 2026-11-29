using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Media;

public class ImageSourceConverterTests : WpfGtkTestBase
{
	sealed class Vm : DependencyObject
	{
		public static readonly DependencyProperty IconProperty =
			DependencyProperty.Register(nameof(Icon), typeof(Uri), typeof(Vm));

		public Uri? Icon
		{
			get => (Uri?)GetValue(IconProperty);
			set => SetValue(IconProperty, value);
		}
	}

	[Fact]
	public void TypeDescriptor_returns_the_ImageSourceConverter_for_ImageSource()
	{
		Assert.IsType<ImageSourceConverter>(TypeDescriptor.GetConverter(typeof(ImageSource)));
		Assert.IsType<ImageSourceConverter>(TypeDescriptor.GetConverter(typeof(BitmapImage)));
	}

	[Fact]
	public void It_converts_a_Uri_and_a_string_to_a_BitmapImage_with_the_same_UriSource()
	{
		var c = new ImageSourceConverter();
		Assert.True(c.CanConvertFrom(typeof(Uri)));
		Assert.True(c.CanConvertFrom(typeof(string)));
		Assert.False(c.CanConvertFrom(typeof(int)));
		var uri = new Uri("data/x.png", UriKind.Relative);
		var fromUri = Assert.IsType<BitmapImage>(c.ConvertFrom(null, CultureInfo.InvariantCulture, uri));
		var fromString = Assert.IsType<BitmapImage>(c.ConvertFrom(null, CultureInfo.InvariantCulture, "data/x.png"));
		Assert.Equal(uri, fromUri.UriSource);
		Assert.Equal(fromUri.UriSource, fromString.UriSource);
		var pack = new Uri("pack://application:,,,/a.png");
		var packUri = Assert.IsType<BitmapImage>(c.ConvertFrom(null, CultureInfo.InvariantCulture, pack));
		var packString = Assert.IsType<BitmapImage>(c.ConvertFrom(null, CultureInfo.InvariantCulture, pack.OriginalString));
		Assert.Equal(packUri.UriSource, packString.UriSource);
		Assert.Throws<NotSupportedException>(() => c.ConvertFrom(null, CultureInfo.InvariantCulture, 5));
	}

	[Fact]
	public void An_Image_Source_bound_to_a_Uri_property_gets_a_BitmapImage_and_follows_changes() => Run(() =>
	{
		var vm = new Vm { Icon = new Uri("data/a.png", UriKind.Relative) };
		var image = new Image();
		image.SetBinding(Image.SourceProperty, new Binding("Icon") { Source = vm });
		var first = Assert.IsType<BitmapImage>(image.Source);
		Assert.Equal(new Uri("data/a.png", UriKind.Relative), first.UriSource);

		vm.Icon = new Uri("data/b.png", UriKind.Relative);
		var second = Assert.IsType<BitmapImage>(image.Source);
		Assert.Equal(new Uri("data/b.png", UriKind.Relative), second.UriSource);
	});
}
