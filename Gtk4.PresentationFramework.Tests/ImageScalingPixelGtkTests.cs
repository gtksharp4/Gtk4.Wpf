using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>An Image scales its bitmap by BitmapScalingMode: WPF's default is plain bilinear, not GTK's smoother filter.</summary>
public class ImageScalingPixelGtkTests : WpfGtkTestBase
{
	// 1 px vertical stripes: even columns white, odd columns black.
	static BitmapSource Stripes(int size)
	{
		var pixels = new byte[size * size * 4];
		for (int y = 0; y < size; y++)
			for (int x = 0; x < size; x++)
			{
				byte v = (byte)(x % 2 == 0 ? 255 : 0);
				int i = (y * size + x) * 4;
				pixels[i] = pixels[i + 1] = pixels[i + 2] = v;
				pixels[i + 3] = 255;
			}
		return BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
	}

	// The grey level of each pixel of the middle row of an Image of the given size, as GTK paints it.
	static byte[] RenderRow(BitmapScalingMode? mode, int sourceSize, int imageSize)
	{
		using var gtk = new GtkDispatcherScope();
		var image = new Image { Source = Stripes(sourceSize), Width = imageSize, Height = imageSize };
		if (mode is { } m) RenderOptions.SetBitmapScalingMode(image, m);
		var win = new WpfWindow { Width = 200, Height = 200, Content = image };
		win.Show();
		try
		{
			GtkState.Require(() => image.IsWidgetCreated && image.Widget.IsMapped && image.Widget.Width == imageSize,
				"image mapped", image);
			GtkPump.For(200);
			var widget = image.Widget;
			var snapshot = new Gtk.Snapshot();
			new Gtk.WidgetPaintable(widget).Snapshot(snapshot, widget.Width, widget.Height);
			var node = snapshot.FreeToNode();
			var texture = widget.Native!.Renderer.RenderTexture(node, node.Bounds);
			var data = texture.Download();
			int stride = data.Length / texture.Height;
			int offsetX = -(int)node.Bounds.X, offsetY = -(int)node.Bounds.Y;
			var row = new byte[imageSize];
			for (int x = 0; x < imageSize; x++)
				row[x] = data[(offsetY + imageSize / 2) * stride + (offsetX + x) * 4 + 1];
			return row;
		}
		finally { win.Close(); }
	}

	[Fact]
	public void The_default_mode_is_bilinear_so_a_5x_downscale_samples_single_texels() => Run(() =>
	{
		// Pixel i's centre maps to source 5i + 2.5, the centre of texel 5i + 2: white for even i, black for odd.
		var row = RenderRow(null, 100, 20);
		for (int i = 0; i < 20; i++)
		{
			if (i % 2 == 0) Assert.True(row[i] >= 250, $"pixel {i} is {row[i]}, not white");
			else Assert.True(row[i] <= 5, $"pixel {i} is {row[i]}, not black");
		}
	});

	[Fact]
	public void Fant_prefilters_the_downscale_to_grey() => Run(() =>
	{
		var row = RenderRow(BitmapScalingMode.Fant, 100, 20);
		Assert.Contains(row, v => v > 30 && v < 225);
	});

	[Fact]
	public void NearestNeighbor_picks_whole_texels_where_linear_blends() => Run(() =>
	{
		// 2.5x: pixel 0 centre is source 1.25, a blend of texels 0 and 1 under bilinear, texel 1 (black) when sampled.
		var nearest = RenderRow(BitmapScalingMode.NearestNeighbor, 100, 40);
		Assert.All(nearest, v => Assert.True(v <= 5 || v >= 250, $"nearest produced {v}"));
		var linear = RenderRow(BitmapScalingMode.Linear, 100, 40);
		Assert.Contains(linear, v => v > 30 && v < 225);
	});
}
