using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI.Text;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfD = System.Windows.Documents;
using WpfM = System.Windows.Media;

namespace Gtk4.WinUI.Tests;

public class TextImageAndIconTests : GtkTestBase
{
	[Fact]
	public void TextBlock_maps_font_alignment_trimming_decorations_and_padding()
	{
		Run(() =>
		{
			var block = new TextBlock
			{
				Text = "x", FontFamily = new FontFamily("Courier New"), FontStyle = FontStyle.Italic,
				FontWeight = Microsoft.UI.Text.FontWeights.Bold, FontSize = 20, TextWrapping = TextWrapping.Wrap,
				TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Right,
				TextDecorations = TextDecorations.Underline, Padding = new Thickness(1, 2, 3, 4), LineHeight = 30,
			};
			var peer = (WpfC.TextBlock)block.Peer;
			Assert.Equal("Courier New", peer.FontFamily.Source);
			Assert.Equal(Wpf.FontStyles.Italic, peer.FontStyle);
			Assert.Equal(Wpf.FontWeights.Bold, peer.FontWeight);
			Assert.Equal(20, peer.FontSize);
			Assert.Equal(Wpf.TextTrimming.CharacterEllipsis, peer.TextTrimming);
			Assert.Equal(Wpf.TextAlignment.Right, peer.TextAlignment);
			Assert.Single(peer.TextDecorations!);
			Assert.Equal(new Wpf.Thickness(1, 2, 3, 4), peer.Padding);
			Assert.Equal(30, peer.LineHeight);
		});
	}

	[Fact]
	public void TextAlignment_values_follow_WinUI_not_WPF()
	{
		Run(() =>
		{
			var block = new TextBlock { TextAlignment = TextAlignment.Center };
			Assert.Equal(Wpf.TextAlignment.Center, ((WpfC.TextBlock)block.Peer).TextAlignment);
			block.TextAlignment = TextAlignment.Justify;
			Assert.Equal(Wpf.TextAlignment.Justify, ((WpfC.TextBlock)block.Peer).TextAlignment);
			block.TextAlignment = TextAlignment.Start;
			Assert.Equal(TextAlignment.Left, block.TextAlignment);
		});
	}

	[Fact]
	public void Inlines_Bold_Italic_Underline_LineBreak_and_Hyperlink_reach_the_peer()
	{
		Run(() =>
		{
			var block = new TextBlock();
			var bold = new Bold();
			bold.Inlines.Add(new Run { Text = "B" });
			var link = new Hyperlink { NavigateUri = new Uri("https://example.com/") };
			link.Inlines.Add(new Run { Text = "link" });
			block.Inlines.Add(new Run { Text = "a", FontSize = 30, Foreground = new SolidColorBrush(Colors.Red) });
			block.Inlines.Add(bold);
			block.Inlines.Add(new Italic());
			block.Inlines.Add(new Underline());
			block.Inlines.Add(new LineBreak());
			block.Inlines.Add(link);
			var peer = (WpfC.TextBlock)block.Peer;
			var inlines = peer.Inlines.ToList();
			Assert.Equal(6, inlines.Count);
			var run = Assert.IsType<WpfD.Run>(inlines[0]);
			Assert.Equal(30, run.FontSize);
			Assert.Equal(WpfM.Colors.Red, ((WpfM.SolidColorBrush)run.Foreground).Color);
			Assert.IsType<WpfD.Bold>(inlines[1]);
			Assert.IsType<WpfD.Italic>(inlines[2]);
			Assert.IsType<WpfD.Underline>(inlines[3]);
			Assert.IsType<WpfD.LineBreak>(inlines[4]);
			Assert.IsType<WpfD.Hyperlink>(inlines[5]);
			Assert.Equal("aB", block.Text.Substring(0, 2));
			Assert.Equal("a", run.Text);
			Assert.Equal("B", ((WpfD.Run)((WpfD.Span)inlines[1]).Inlines.Single()).Text);
		});
	}

	[Fact]
	public void Editing_a_nested_inline_or_a_run_property_refreshes_the_peer()
	{
		Run(() =>
		{
			var block = new TextBlock();
			var inner = new Run { Text = "in" };
			var italic = new Italic();
			italic.Inlines.Add(inner);
			block.Inlines.Add(italic);
			inner.Text = "changed";
			Assert.Equal("changed", block.Text);
			var peerRun = (WpfD.Run)((WpfD.Span)((WpfC.TextBlock)block.Peer).Inlines.Single()).Inlines.Single();
			Assert.Equal("changed", peerRun.Text);
			inner.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
			peerRun = (WpfD.Run)((WpfD.Span)((WpfC.TextBlock)block.Peer).Inlines.Single()).Inlines.Single();
			Assert.Equal(Wpf.FontWeights.Bold, peerRun.FontWeight);
			italic.Inlines.Add(new Run { Text = "!" });
			Assert.Equal("changed!", block.Text);
		});
	}

	[Fact]
	public void Hyperlink_Click_is_raised_by_the_peer_and_the_uri_is_kept()
	{
		Run(() =>
		{
			var block = new TextBlock();
			var link = new Hyperlink { NavigateUri = new Uri("https://example.com/") };
			link.Inlines.Add(new Run { Text = "go" });
			int clicks = 0;
			link.Click += (s, e) => { Assert.Same(link, s); clicks++; };
			block.Inlines.Add(link);
			var peerLink = (WpfD.Hyperlink)((WpfC.TextBlock)block.Peer).Inlines.Single();
			peerLink.OnClick();
			Assert.Equal(1, clicks);
			Assert.Equal("https://example.com/", link.NavigateUri.ToString());
		});
	}

	[Fact]
	public void RichTextBlock_joins_paragraphs_with_line_breaks()
	{
		Run(() =>
		{
			var rich = new RichTextBlock { FontSize = 18, TextWrapping = TextWrapping.NoWrap };
			var first = new Paragraph();
			first.Inlines.Add(new Run { Text = "one" });
			var second = new Paragraph { FontWeight = Microsoft.UI.Text.FontWeights.Bold };
			second.Inlines.Add(new Run { Text = "two" });
			rich.Blocks.Add(first);
			rich.Blocks.Add(second);
			var peer = (WpfC.TextBlock)rich.Peer;
			var inlines = peer.Inlines.ToList();
			Assert.Equal(3, inlines.Count);
			Assert.IsType<WpfD.LineBreak>(inlines[1]);
			Assert.Equal(Wpf.FontWeights.Bold, ((WpfD.Span)inlines[2]).FontWeight);
			Assert.Equal(18, peer.FontSize);
			Assert.Equal(Wpf.TextWrapping.NoWrap, peer.TextWrapping);
			first.Inlines.Add(new Run { Text = "!" });
			Assert.Equal(2, ((WpfD.Span)peer.Inlines.First()).Inlines.Count);
		});
	}

	[Fact]
	public void FontIcon_and_SymbolIcon_draw_a_glyph_as_text()
	{
		Run(() =>
		{
			var font = new FontIcon { Glyph = "\uE700", FontSize = 16, FontFamily = new FontFamily("Segoe MDL2 Assets") };
			var text = (WpfC.TextBlock)font.Peer;
			Assert.Equal("\uE700", text.Text);
			Assert.Equal(16, text.FontSize);
			Assert.Equal("Segoe MDL2 Assets", text.FontFamily.Source);
			var symbol = new SymbolIcon(Symbol.Home);
			Assert.Equal(((char)57615).ToString(), ((WpfC.TextBlock)symbol.Peer).Text);
			symbol.Symbol = Symbol.Save;
			Assert.Equal(((char)(int)Symbol.Save).ToString(), ((WpfC.TextBlock)symbol.Peer).Text);
			font.Foreground = new SolidColorBrush(Colors.Green);
			Assert.Equal(WpfM.Colors.Green, ((WpfM.SolidColorBrush)text.Foreground).Color);
			Assert.Equal(Symbol.Home, new SymbolIconSource { Symbol = Symbol.Home }.Symbol);
		});
	}

	static string WritePng(string name, int width, int height)
	{
		string dir = Path.Combine(AppContext.BaseDirectory, "Assets");
		Directory.CreateDirectory(dir);
		string path = Path.Combine(dir, name);
		byte[] Chunk(string type, byte[] data)
		{
			var body = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
			uint crc = 0xFFFFFFFF;
			foreach (var b in body)
			{
				crc ^= b;
				for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
			}
			crc ^= 0xFFFFFFFF;
			byte[] Be(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
			return Be((uint)data.Length).Concat(body).Concat(Be(crc)).ToArray();
		}
		var raw = new MemoryStream();
		for (int y = 0; y < height; y++)
		{
			raw.WriteByte(0);
			for (int x = 0; x < width; x++) raw.Write(new byte[] { 200, 30, 30 }, 0, 3);
		}
		var compressed = new MemoryStream();
		using (var z = new ZLibStream(compressed, CompressionMode.Compress, true))
			z.Write(raw.ToArray(), 0, (int)raw.Length);
		byte[] header = new byte[13];
		void Put(int at, uint v) { header[at] = (byte)(v >> 24); header[at + 1] = (byte)(v >> 16); header[at + 2] = (byte)(v >> 8); header[at + 3] = (byte)v; }
		Put(0, (uint)width);
		Put(4, (uint)height);
		header[8] = 8;
		header[9] = 2;
		var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }
			.Concat(Chunk("IHDR", header)).Concat(Chunk("IDAT", compressed.ToArray())).Concat(Chunk("IEND", new byte[0])).ToArray();
		File.WriteAllBytes(path, png);
		return path;
	}

	[Theory]
	[InlineData("ms-appx:///Assets/p2-a.png")]
	[InlineData("Assets/p2-a.png")]
	[InlineData("/Assets/p2-a.png")]
	public void BitmapImage_loads_ms_appx_and_relative_paths_into_an_Image(string uri)
	{
		WritePng("p2-a.png", 6, 4);
		Run(() =>
		{
			var bitmap = new BitmapImage(new Uri(uri, UriKind.RelativeOrAbsolute));
			Assert.Equal(6, bitmap.PixelWidth);
			Assert.Equal(4, bitmap.PixelHeight);
			var image = new Image { Source = bitmap, Stretch = Stretch.Fill };
			var peer = (WpfC.Image)image.Peer;
			Assert.NotNull(peer.Source);
			Assert.Equal(WpfM.Stretch.Fill, peer.Stretch);
			Assert.Equal(6, ((System.Windows.Media.Imaging.BitmapSource)peer.Source).PixelWidth);
		});
	}

	[Fact]
	public void A_missing_image_raises_ImageFailed_and_the_Image_forwards_it()
	{
		Run(() =>
		{
			var bitmap = new BitmapImage();
			string? failed = null;
			string? onImage = null;
			bitmap.ImageFailed += (s, e) => failed = e.ErrorMessage;
			var image = new Image { Source = bitmap };
			image.ImageFailed += (s, e) => onImage = e.ErrorMessage;
			bitmap.UriSource = new Uri("ms-appx:///Assets/does-not-exist.png");
			Assert.True(Pump(() => failed != null && onImage != null, 3000));
			Assert.Contains("does-not-exist.png", failed);
			Assert.Null(((WpfC.Image)image.Peer).Source);
		});
	}

	[Fact]
	public void ImageOpened_is_raised_after_a_handler_added_following_the_uri_assignment()
	{
		WritePng("p2-b.png", 2, 2);
		Run(() =>
		{
			var bitmap = new BitmapImage(new Uri("ms-appx:///Assets/p2-b.png"));
			bool opened = false;
			bitmap.ImageOpened += (s, e) => opened = true;
			Assert.True(Pump(() => opened, 3000));
		});
	}

	[Fact]
	public void Changing_the_Source_uri_of_a_shown_bitmap_updates_the_Image()
	{
		WritePng("p2-c.png", 3, 3);
		WritePng("p2-d.png", 5, 5);
		Run(() =>
		{
			var bitmap = new BitmapImage(new Uri("ms-appx:///Assets/p2-c.png"));
			var image = new Image { Source = bitmap };
			Assert.Equal(3, ((System.Windows.Media.Imaging.BitmapSource)((WpfC.Image)image.Peer).Source!).PixelWidth);
			bitmap.UriSource = new Uri("ms-appx:///Assets/p2-d.png");
			Assert.Equal(5, ((System.Windows.Media.Imaging.BitmapSource)((WpfC.Image)image.Peer).Source!).PixelWidth);
		});
	}

	[Fact]
	public void The_XAML_string_for_an_image_source_resolves_ms_appx()
	{
		WritePng("p2-e.png", 2, 2);
		Run(() =>
		{
			var source = (ImageSource)Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue(
				typeof(ImageSource), "ms-appx:///Assets/p2-e.png");
			var image = new Image { Source = source };
			Assert.NotNull(((WpfC.Image)image.Peer).Source);
		});
	}
}
