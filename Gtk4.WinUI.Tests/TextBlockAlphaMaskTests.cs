using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Xunit;
using TextDecorations = global::Windows.UI.Text.TextDecorations;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>TextBlock.GetAlphaMask: a snapshot of the shape of the text, used by masks and drop shadows.</summary>
public class TextBlockAlphaMaskTests : GtkTestBase
{
	readonly Compositor _c = new Compositor();

	static byte[] Render(Visual root, int width, int height, out int stride)
	{
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, width, height);
		using (var cr = new Cairo.Context(surface))
			CompositionRenderer.Paint(root, cr, width, height);
		surface.Flush();
		stride = surface.Stride;
		var data = new byte[stride * height];
		Marshal.Copy(surface.DataPtr, data, 0, data.Length);
		return data;
	}

	/// <summary>The fraction of pixels whose alpha is above 128, and whether a row has both kinds.</summary>
	static double Coverage(byte[] data, int stride, int width, int height, out bool mixedRow)
	{
		int opaque = 0;
		mixedRow = false;
		for (int y = 0; y < height; y++)
		{
			int inRow = 0;
			for (int x = 0; x < width; x++)
				if (data[y * stride + x * 4 + 3] > 128)
					inRow++;
			opaque += inRow;
			if (inRow > 0 && inRow < width)
				mixedRow = true;
		}
		return opaque / (double)(width * height);
	}

	static Window Show(TextBlock block)
	{
		var window = new Window { NoActivate = true, Content = block };
		window.Activate();
		return window;
	}

	[Fact]
	public void The_alpha_mask_of_a_TextBlock_has_the_shape_of_the_glyphs()
	{
		Run(() =>
		{
			var block = new TextBlock
			{
				Text = "HIH", FontSize = 60, FontWeight = Microsoft.UI.Text.FontWeights.Bold,
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			};
			var window = Show(block);
			try
			{
				Assert.True(Pump(() => block.ActualWidth > 0 && block.ActualHeight > 0), "not laid out");
				int w = (int)Math.Ceiling(block.ActualWidth), h = (int)Math.Ceiling(block.ActualHeight);
				var masked = _c.CreateMaskBrush();
				masked.Source = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
				masked.Mask = block.GetAlphaMask();
				var sprite = _c.CreateSpriteVisual();
				sprite.Size = new Vector2(w, h);
				sprite.Brush = masked;
				var data = Render(sprite, w, h, out int stride);
				double coverage = Coverage(data, stride, w, h, out bool mixed);
				Assert.True(coverage > 0.05 && coverage < 0.6, $"glyph coverage {coverage}");
				Assert.True(mixed, "a row has both ink and clear pixels");
				for (int i = 0; i < data.Length; i += 4)
					if (data[i + 3] > 250)
					{
						Assert.True(data[i] > 250 && data[i + 2] < 5, "the ink takes the colour of the source brush");
						break;
					}
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_drop_shadow_with_the_mask_of_a_TextBlock_draws_the_text_shape()
	{
		Run(() =>
		{
			var block = new TextBlock
			{
				Text = "HIH", FontSize = 60, FontWeight = Microsoft.UI.Text.FontWeights.Bold,
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			};
			var window = Show(block);
			try
			{
				Assert.True(Pump(() => block.ActualWidth > 0 && block.ActualHeight > 0), "not laid out");
				int w = (int)Math.Ceiling(block.ActualWidth), h = (int)Math.Ceiling(block.ActualHeight);
				var sprite = _c.CreateSpriteVisual();
				sprite.Size = new Vector2(w, h);
				var shadow = _c.CreateDropShadow();
				shadow.BlurRadius = 0;
				shadow.Color = Color.FromArgb(255, 0, 255, 0);
				shadow.Mask = block.GetAlphaMask();
				shadow.Offset = new Vector3(w, 0, 0);
				sprite.Shadow = shadow;
				var root = _c.CreateContainerVisual();
				root.Children.InsertAtTop(sprite);
				var data = Render(root, 2 * w, h, out int stride);
				int ink = 0, clear = 0;
				for (int y = 0; y < h; y++)
					for (int x = 0; x < 2 * w; x++)
					{
						int i = y * stride + x * 4;
						if (x < w)
						{
							Assert.True(data[i + 3] < 5, "the sprite itself paints nothing");
						}
						else if (data[i + 3] > 250 && data[i + 1] > 250)
						{
							ink++;
						}
						else if (data[i + 3] < 5)
						{
							clear++;
						}
					}
				Assert.True(ink > 0 && clear > ink / 4, $"ink {ink}, clear {clear}");
				Assert.True(ink < w * h * 0.6, $"the shadow is the glyphs, not the box ({ink} of {w * h})");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_alpha_mask_of_a_TextBlock_without_text_or_size_paints_nothing()
	{
		Run(() =>
		{
			var block = new TextBlock();
			var masked = _c.CreateMaskBrush();
			masked.Source = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
			masked.Mask = block.GetAlphaMask();
			var sprite = _c.CreateSpriteVisual();
			sprite.Size = new Vector2(10, 10);
			sprite.Brush = masked;
			var data = Render(sprite, 10, 10, out int stride);
			Assert.Equal(0, Coverage(data, stride, 10, 10, out _));
		});
	}

	[Fact]
	public void The_alpha_mask_is_a_snapshot_of_the_text_when_it_was_taken()
	{
		Run(() =>
		{
			var block = new TextBlock
			{
				Text = "HIH", FontSize = 40, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
			};
			var window = Show(block);
			try
			{
				Assert.True(Pump(() => block.ActualWidth > 0), "not laid out");
				int w = (int)Math.Ceiling(block.ActualWidth), h = (int)Math.Ceiling(block.ActualHeight);
				var mask = block.GetAlphaMask();
				block.Text = "";
				Pump(() => block.ActualWidth == 0);
				var masked = _c.CreateMaskBrush();
				masked.Source = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
				masked.Mask = mask;
				var sprite = _c.CreateSpriteVisual();
				sprite.Size = new Vector2(w, h);
				sprite.Brush = masked;
				var data = Render(sprite, w, h, out int stride);
				Assert.True(Coverage(data, stride, w, h, out _) > 0.02);
			}
			finally
			{
				window.Close();
			}
		});
	}

	static void MaskedSprite(Compositor c, CompositionBrush mask, int w, int h, out SpriteVisual sprite)
	{
		var masked = c.CreateMaskBrush();
		masked.Source = c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
		masked.Mask = mask;
		sprite = c.CreateSpriteVisual();
		sprite.Size = new Vector2(w, h);
		sprite.Brush = masked;
	}

	[Fact]
	public void The_alpha_mask_of_a_padded_TextBlock_keeps_the_glyphs_inside_the_padding()
	{
		Run(() =>
		{
			var block = new TextBlock
			{
				Text = "HIH", FontSize = 40, Padding = new Thickness(20),
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			};
			var window = Show(block);
			try
			{
				Assert.True(Pump(() => block.ActualWidth > 40 && block.ActualHeight > 40), "not laid out");
				int w = (int)Math.Ceiling(block.ActualWidth), h = (int)Math.Ceiling(block.ActualHeight);
				var mask = (CompositionSurfaceBrush)block.GetAlphaMask();
				var size = ((CompositionDrawingSurface)mask.Surface).SizeInt32;
				w = size.Width;
				h = size.Height;
				MaskedSprite(_c, mask, w, h, out var sprite);
				var data = Render(sprite, w, h, out int stride);
				int minX = w, minY = h, maxX = -1, maxY = -1;
				for (int y = 0; y < h; y++)
					for (int x = 0; x < w; x++)
						if (data[y * stride + x * 4 + 3] > 128)
						{
							minX = Math.Min(minX, x);
							minY = Math.Min(minY, y);
							maxX = Math.Max(maxX, x);
							maxY = Math.Max(maxY, y);
						}
				Assert.True(maxX >= 0, "the mask has ink");
				Assert.True(minX >= 19, $"leftmost ink {minX} is inside the 20 px padding");
				Assert.True(minY >= 19, $"topmost ink {minY} is inside the 20 px padding");
				Assert.True(maxX <= w - 19 && maxY <= h - 19, $"ink ends at {maxX},{maxY} of {w}x{h}");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_alpha_mask_includes_the_underline_of_the_block()
	{
		Run(() =>
		{
			int Rows(TextDecorations decorations, out int w)
			{
				var block = new TextBlock
				{
					Text = "HIH", FontSize = 40, TextDecorations = decorations,
					HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
				};
				var window = Show(block);
				try
				{
					Assert.True(Pump(() => block.ActualWidth > 0 && block.ActualHeight > 0), "not laid out");
					w = (int)Math.Ceiling(block.ActualWidth);
					int h = (int)Math.Ceiling(block.ActualHeight);
					MaskedSprite(_c, block.GetAlphaMask(), w, h, out var sprite);
					var data = Render(sprite, w, h, out int stride);
					int wide = 0;
					for (int y = 0; y < h; y++)
					{
						int ink = 0;
						for (int x = 0; x < w; x++)
							if (data[y * stride + x * 4 + 3] > 128)
								ink++;
						if (ink > w * 0.8)
							wide++;
					}
					return wide;
				}
				finally
				{
					window.Close();
				}
			}

			Assert.Equal(0, Rows(TextDecorations.None, out _));
			Assert.True(Rows(TextDecorations.Underline, out _) > 0, "a row spans most of the text width");
		});
	}
}
