using System;
using System.IO;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;
using Windows.UI.Text;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class ConvertValueTests
{
	static object Convert(Type type, string text) => XamlBindingHelper.ConvertValue(type, text);

	[Fact]
	public void Strings_and_primitives()
	{
		Assert.Equal("x", Convert(typeof(string), "x"));
		Assert.Equal(true, Convert(typeof(bool), "True"));
		Assert.Equal(false, Convert(typeof(bool), "false"));
		Assert.Equal(12, Convert(typeof(int), "12"));
		Assert.Equal(1.5, Convert(typeof(double), "1.5"));
		Assert.Equal(2.5f, Convert(typeof(float), "2.5"));
		Assert.Equal((byte)7, Convert(typeof(byte), "7"));
		Assert.Equal(5L, Convert(typeof(long), "5"));
	}

	[Fact]
	public void Doubles_use_the_invariant_culture_and_Auto_is_NaN()
	{
		var old = System.Globalization.CultureInfo.CurrentCulture;
		System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
		try
		{
			Assert.Equal(1.5, Convert(typeof(double), "1.5"));
		}
		finally { System.Globalization.CultureInfo.CurrentCulture = old; }
		Assert.True(double.IsNaN((double)Convert(typeof(double), "Auto")));
	}

	[Fact]
	public void Enums_including_comma_flags()
	{
		Assert.Equal(Visibility.Collapsed, Convert(typeof(Visibility), "Collapsed"));
		Assert.Equal(HorizontalAlignment.Center, Convert(typeof(HorizontalAlignment), "center"));
		Assert.Equal(System.IO.FileAttributes.ReadOnly | System.IO.FileAttributes.Hidden,
			Convert(typeof(System.IO.FileAttributes), "ReadOnly, Hidden"));
	}

	[Fact]
	public void Thickness_in_one_two_and_four_numbers()
	{
		Assert.Equal(new Thickness(4), Convert(typeof(Thickness), "4"));
		Assert.Equal(new Thickness(1, 2, 1, 2), Convert(typeof(Thickness), "1,2"));
		Assert.Equal(new Thickness(1, 2, 3, 4), Convert(typeof(Thickness), "1, 2, 3, 4"));
		Assert.Throws<XamlParseException>(() => Convert(typeof(Thickness), "1,2,3"));
	}

	[Fact]
	public void CornerRadius()
	{
		Assert.Equal(new CornerRadius(8), Convert(typeof(CornerRadius), "8"));
		Assert.Equal(new CornerRadius(1, 2, 3, 4), Convert(typeof(CornerRadius), "1,2,3,4"));
	}

	[Fact]
	public void GridLength_auto_star_and_pixels()
	{
		Assert.True(((GridLength)Convert(typeof(GridLength), "Auto")).IsAuto);
		var star = (GridLength)Convert(typeof(GridLength), "*");
		Assert.True(star.IsStar);
		Assert.Equal(1.0, star.Value);
		var two = (GridLength)Convert(typeof(GridLength), "2*");
		Assert.Equal(2.0, two.Value);
		var pixels = (GridLength)Convert(typeof(GridLength), "100");
		Assert.True(pixels.IsAbsolute);
		Assert.Equal(100.0, pixels.Value);
	}

	[Theory]
	[InlineData("Red", 255, 255, 0, 0)]
	[InlineData("transparent", 0, 255, 255, 255)]
	[InlineData("#F00", 255, 255, 0, 0)]
	[InlineData("#8F00", 0x88, 255, 0, 0)]
	[InlineData("#112233", 255, 0x11, 0x22, 0x33)]
	[InlineData("#80112233", 0x80, 0x11, 0x22, 0x33)]
	public void Colors_by_name_and_hex(string text, int a, int r, int g, int b)
	{
		Assert.Equal(Color.FromArgb((byte)a, (byte)r, (byte)g, (byte)b), Convert(typeof(Color), text));
	}

	[Fact]
	public void A_Brush_is_a_SolidColorBrush()
	{
		var brush = Assert.IsType<SolidColorBrush>(Convert(typeof(Brush), "Blue"));
		Assert.Equal(Colors.Blue, brush.Color);
	}

	[Fact]
	public void FontWeight_by_name_and_number()
	{
		Assert.Equal(700, ((FontWeight)Convert(typeof(FontWeight), "Bold")).Weight);
		Assert.Equal(350, ((FontWeight)Convert(typeof(FontWeight), "350")).Weight);
	}

	[Fact]
	public void Uri_relative_and_absolute()
	{
		Assert.Equal(new Uri("Assets/a.png", UriKind.Relative), Convert(typeof(Uri), "Assets/a.png"));
		Assert.Equal(new Uri("https://example.org/x"), Convert(typeof(Uri), "https://example.org/x"));
	}

	[Theory]
	[InlineData("Assets/AppIcon.ico")]
	[InlineData("ms-appx:///Assets/AppIcon.ico")]
	[InlineData("/Assets/AppIcon.ico")]
	public void An_image_path_resolves_against_the_application_directory(string text)
	{
		var image = Assert.IsType<BitmapImage>(Convert(typeof(ImageSource), text));
		string expected = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"));
		Assert.Equal(expected, image.UriSource.LocalPath);
		Assert.IsType<BitmapImage>(Convert(typeof(BitmapImage), text));
	}

	[Fact]
	public void A_value_that_is_already_of_the_type_is_returned_as_is()
	{
		var brush = new SolidColorBrush();
		Assert.Same(brush, XamlBindingHelper.ConvertValue(typeof(Brush), brush));
	}

	[Fact]
	public void An_unsupported_target_and_a_bad_value_throw_XamlParseException()
	{
		Assert.Throws<XamlParseException>(() => Convert(typeof(Button), "x"));
		Assert.Throws<XamlParseException>(() => Convert(typeof(Color), "NotAColor"));
		Assert.Throws<XamlParseException>(() => Convert(typeof(int), "abc"));
		Assert.Throws<XamlParseException>(() => Convert(typeof(Visibility), "Hidden"));
	}

	[Fact]
	public void The_title_bar_icon_with_an_unreadable_icon_file_falls_back_silently()
	{
		var bar = new TitleBar
		{
			Title = "t",
			IconSource = new ImageIconSource { ImageSource = (ImageSource)Convert(typeof(ImageSource), "Assets/missing.ico") },
		};
		Assert.Equal("t", bar.Title);
	}

	[Fact]
	public void InputScope_converts_from_a_name_value()
	{
		var scope = (Microsoft.UI.Xaml.Input.InputScope)Convert(typeof(Microsoft.UI.Xaml.Input.InputScope), "Number");
		Assert.Equal(Microsoft.UI.Xaml.Input.InputScopeNameValue.Number, Assert.Single(scope.Names).NameValue);
		Assert.Throws<XamlParseException>(() => Convert(typeof(Microsoft.UI.Xaml.Input.InputScope), "NoSuchScope"));
	}
}
