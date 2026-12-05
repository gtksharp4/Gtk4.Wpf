using System;
using System.IO;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>BitmapIcon, BitmapIconSource, ImageIcon and SystemBackdropElement.</summary>
public class IconAndBackdropTests : GtkTestBase
{
	// A 1 x 1 PNG.
	static readonly byte[] Png = Convert.FromBase64String(
		"iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

	static string PngFile()
	{
		string path = Path.Combine(Path.GetTempPath(), "bitmapicon-" + Guid.NewGuid().ToString("N") + ".png");
		File.WriteAllBytes(path, Png);
		return path;
	}

	[Fact]
	public void BitmapIcon_loads_its_UriSource_into_an_image()
	{
		Run(() =>
		{
			string path = PngFile();
			try
			{
				var icon = new BitmapIcon();
				Assert.True(icon.ShowAsMonochrome);
				Assert.Null(icon.UriSource);
				var image = (WpfC.Image)icon.Peer;
				Assert.Null(image.Source);
				icon.UriSource = new Uri(path);
				Assert.NotNull(image.Source);
				icon.UriSource = null!;
				Assert.Null(image.Source);
			}
			finally
			{
				File.Delete(path);
			}
		});
	}

	[Fact]
	public void BitmapIconSource_builds_a_BitmapIcon_for_the_shell_controls()
	{
		Run(() =>
		{
			string path = PngFile();
			try
			{
				var source = new BitmapIconSource { UriSource = new Uri(path), ShowAsMonochrome = false };
				var bar = new InfoBar { IconSource = source };
				var icon = Assert.IsType<BitmapIcon>(bar.TemplateSettings.IconElement);
				Assert.Equal(new Uri(path), icon.UriSource);
			}
			finally
			{
				File.Delete(path);
			}
		});
	}

	[Fact]
	public void ImageIcon_shows_its_Source_and_follows_it()
	{
		Run(() =>
		{
			string path = PngFile();
			try
			{
				var bitmap = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage();
				var icon = new ImageIcon { Source = bitmap };
				var image = (WpfC.Image)icon.Peer;
				Assert.Null(image.Source);
				bitmap.UriSource = new Uri(path);
				Assert.NotNull(image.Source);
				icon.Source = null!;
				Assert.Null(image.Source);
			}
			finally
			{
				File.Delete(path);
			}
		});
	}

	[Fact]
	public void The_glyph_icons_keep_their_foreground_after_the_change_to_picture_icons()
	{
		Run(() =>
		{
			var icon = new SymbolIcon(Symbol.Home) { Foreground = new SolidColorBrush(Microsoft.UI.Colors.Red) };
			var glyph = Assert.IsType<WpfC.TextBlock>(icon.Peer);
			var brush = Assert.IsType<System.Windows.Media.SolidColorBrush>(glyph.Foreground);
			Assert.Equal(System.Windows.Media.Colors.Red, brush.Color);
			var picture = new BitmapIcon();
			Assert.IsType<WpfC.Image>(picture.Peer);
			picture.Foreground = new SolidColorBrush(Microsoft.UI.Colors.Red);
			Assert.NotNull(picture.Foreground);
		});
	}

	[Fact]
	public void SystemBackdropElement_draws_a_flat_fill_with_its_corner_radius()
	{
		Run(() =>
		{
			var backdrop = new MicaBackdrop();
			var element = new SystemBackdropElement { SystemBackdrop = backdrop, CornerRadius = new CornerRadius(6) };
			Assert.Same(backdrop, element.SystemBackdrop);
			var border = (WpfC.Border)element.Peer;
			Assert.NotNull(border.Background);
			Assert.Equal(6, border.CornerRadius.TopLeft);
			Assert.Equal(default, new SystemBackdropElement().CornerRadius);
		});
	}
}
