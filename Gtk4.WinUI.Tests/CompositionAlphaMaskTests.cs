using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.Scenes;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// GetAlphaMask of Image and Shape, Shape.GeometryTransform, the playback rate limits, the ListItem indexers of the
/// composition collections and SetTarget of the system backdrop controllers.
/// </summary>
public class CompositionAlphaMaskTests : GtkTestBase
{
	readonly Compositor _c = new Compositor();

	static (int A, int R, int G, int B) Read(Visual root, int width, int height, int x, int y)
	{
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, width, height);
		using (var cr = new Cairo.Context(surface))
			CompositionRenderer.Paint(root, cr, width, height);
		surface.Flush();
		var data = new byte[4];
		Marshal.Copy(surface.DataPtr + y * surface.Stride + x * 4, data, 0, 4);
		return (data[3], data[2], data[1], data[0]);
	}

	SpriteVisual Sprite(int width, int height)
	{
		var sprite = _c.CreateSpriteVisual();
		sprite.Size = new Vector2(width, height);
		return sprite;
	}

	// ---- constants and indexers ---------------------------------------------------------------------------

	[Fact]
	public void The_playback_rate_limits_bracket_every_usable_rate()
	{
		Assert.True(AnimationController.MinPlaybackRate <= 0f);
		Assert.True(AnimationController.MaxPlaybackRate >= 1f);
		Assert.True(Compositor.MinGlobalPlaybackRate <= 0f);
		Assert.True(Compositor.MaxGlobalPlaybackRate >= 1f);
		Assert.True(AnimationController.MinPlaybackRate < AnimationController.MaxPlaybackRate);
		Assert.True(Compositor.MinGlobalPlaybackRate < Compositor.MaxGlobalPlaybackRate);
	}

	[Theory]
	[InlineData(typeof(CompositionColorGradientStopCollection))]
	[InlineData(typeof(CompositionShapeCollection))]
	[InlineData(typeof(CompositionStrokeDashArray))]
	[InlineData(typeof(SceneNodeCollection))]
	[InlineData(typeof(SceneComponentCollection))]
	public void The_indexer_of_a_composition_collection_is_named_ListItem(Type type)
	{
		var indexer = type.GetProperties().Single(p => p.GetIndexParameters().Length == 1);
		Assert.Equal("ListItem", indexer.Name);
		Assert.Equal("ListItem", type.GetCustomAttribute<DefaultMemberAttribute>()!.MemberName);
	}

	[Fact]
	public void The_ListItem_indexer_still_reads_and_writes_the_item()
	{
		var stops = _c.CreateColorGradientStop(0.5f, Color.FromArgb(255, 1, 2, 3));
		var brush = _c.CreateLinearGradientBrush();
		brush.ColorStops.Add(stops);
		Assert.Same(stops, brush.ColorStops[0]);
	}

	// ---- system backdrop SetTarget -----------------------------------------------------------------------

	[Fact]
	public void SetTarget_of_the_backdrop_controllers_returns_false_and_attaches_nothing()
	{
		Run(() =>
		{
			ISystemBackdropController mica = new MicaController();
			ISystemBackdropController acrylic = new DesktopAcrylicController();
			Assert.False(mica.SetTarget(new WindowId(7), null!));
			Assert.False(acrylic.SetTarget(new WindowId(7), null!));
			Assert.False(new MicaController().SetTarget(default, null!));
			Assert.False(new DesktopAcrylicController().SetTarget(default, null!));
		});
	}

	// ---- Shape ---------------------------------------------------------------------------------------------

	static Window Show(FrameworkElement element, Func<bool> ready, out bool laidOut)
	{
		var window = new Window { NoActivate = true, Content = element };
		window.Activate();
		laidOut = Pump(ready);
		return window;
	}

	[Fact]
	public void The_alpha_mask_of_an_Ellipse_is_opaque_inside_and_transparent_in_the_corner_of_a_mask_brush()
	{
		Run(() =>
		{
			var ellipse = new Ellipse
			{
				Width = 80, Height = 60, Fill = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0)),
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			};
			var window = Show(ellipse, () => ellipse.ActualWidth > 0, out var laidOut);
			try
			{
				Assert.True(laidOut, "not laid out");
				var mask = ellipse.GetAlphaMask();
				Assert.IsAssignableFrom<CompositionBrush>(mask);
				var blue = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
				var masked = _c.CreateMaskBrush();
				masked.Source = blue;
				masked.Mask = mask;
				var sprite = Sprite(80, 60);
				sprite.Brush = masked;
				var centre = Read(sprite, 80, 60, 40, 30);
				Assert.True(centre.A > 250 && centre.B > 250 && centre.R < 5, $"the centre: {centre}");
				var corner = Read(sprite, 80, 60, 1, 1);
				Assert.True(corner.A < 5, $"the corner of the bounding box: {corner}");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_alpha_mask_of_a_Shape_shapes_a_drop_shadow()
	{
		Run(() =>
		{
			var ellipse = new Ellipse
			{
				Width = 40, Height = 40, Fill = new SolidColorBrush(Color.FromArgb(255, 0, 0, 0)),
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			};
			var window = Show(ellipse, () => ellipse.ActualWidth > 0, out var laidOut);
			try
			{
				Assert.True(laidOut, "not laid out");
				var sprite = Sprite(40, 40);
				var shadow = _c.CreateDropShadow();
				shadow.BlurRadius = 0;
				shadow.Color = Color.FromArgb(255, 0, 255, 0);
				shadow.Mask = ellipse.GetAlphaMask();
				shadow.Offset = new Vector3(60, 0, 0);
				sprite.Shadow = shadow;
				var root = _c.CreateContainerVisual();
				root.Children.InsertAtTop(sprite);
				var inside = Read(root, 120, 40, 60 + 20, 20);
				Assert.True(inside.G > 250 && inside.A > 250, $"the shadow of the ellipse: {inside}");
				var corner = Read(root, 120, 40, 60 + 1, 1);
				Assert.True(corner.A < 5, $"a corner of the shadow box is clear: {corner}");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_Shape_without_a_size_gives_a_mask_that_paints_nothing()
	{
		Run(() =>
		{
			var rectangle = new Rectangle { Fill = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0)) };
			var masked = _c.CreateMaskBrush();
			masked.Source = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
			masked.Mask = rectangle.GetAlphaMask();
			var sprite = Sprite(10, 10);
			sprite.Brush = masked;
			Assert.True(Read(sprite, 10, 10, 5, 5).A < 5);
		});
	}

	[Fact]
	public void GeometryTransform_of_a_stretched_Path_scales_the_geometry_into_the_area()
	{
		Run(() =>
		{
			var path = new Microsoft.UI.Xaml.Shapes.Path
			{
				Data = new RectangleGeometry { Rect = new global::Windows.Foundation.Rect(0, 0, 10, 10) },
				Fill = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0)), Stretch = Stretch.Fill,
				Width = 100, Height = 50,
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			};
			var window = Show(path, () => path.ActualWidth > 0, out var laidOut);
			try
			{
				Assert.True(laidOut, "not laid out");
				var transform = Assert.IsType<MatrixTransform>(path.GeometryTransform);
				Assert.Equal(10, transform.Matrix.M11, 3);
				Assert.Equal(5, transform.Matrix.M22, 3);
				path.Stretch = Stretch.None;
				Assert.True(Pump(() => ((MatrixTransform)path.GeometryTransform).Matrix.M11 == 1.0), "not identity");
			}
			finally
			{
				window.Close();
			}
		});
	}

	// ---- Image ----------------------------------------------------------------------------------------------

	/// <summary>A 4 by 2 PNG: the left two columns opaque red, the right two columns fully transparent.</summary>
	static InMemoryRandomAccessStream HalfPng()
	{
		var bgra = new byte[4 * 2 * 4];
		for (int y = 0; y < 2; y++)
			for (int x = 0; x < 2; x++)
			{
				int i = (y * 4 + x) * 4;
				bgra[i + 2] = 255;
				bgra[i + 3] = 255;
			}
		var stream = new InMemoryRandomAccessStream();
		var encoder = BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream).GetAwaiter().GetResult();
		encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, 4, 2, 96, 96, bgra);
		encoder.FlushAsync().GetAwaiter().GetResult();
		return stream;
	}

	[Fact]
	public void The_alpha_mask_of_an_Image_carries_the_alpha_of_its_bitmap_stretched_into_the_area()
	{
		Run(() =>
		{
			using var stream = HalfPng();
			var bitmap = new BitmapImage();
			bitmap.SetSource(stream);
			var image = new Image { Source = bitmap, Stretch = Stretch.Fill };
			var masked = _c.CreateMaskBrush();
			masked.Source = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
			masked.Mask = image.GetAlphaMask();
			var sprite = Sprite(40, 20);
			sprite.Brush = masked;
			var left = Read(sprite, 40, 20, 5, 10);
			Assert.True(left.A > 250 && left.B > 250, $"left, opaque part: {left}");
			var right = Read(sprite, 40, 20, 35, 10);
			Assert.True(right.A < 5, $"right, transparent part: {right}");
		});
	}

	[Fact]
	public void The_alpha_mask_of_an_Image_without_a_bitmap_paints_nothing()
	{
		Run(() =>
		{
			var masked = _c.CreateMaskBrush();
			masked.Source = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
			masked.Mask = new Image().GetAlphaMask();
			var sprite = Sprite(10, 10);
			sprite.Brush = masked;
			Assert.True(Read(sprite, 10, 10, 5, 5).A < 5);
		});
	}

	// ---- size limits ------------------------------------------------------------------------------------------

	[Theory]
	[InlineData(5000, 5000)]
	[InlineData(4050, 4050)]
	[InlineData(20000, 100)]
	public void An_alpha_mask_of_a_large_area_is_scaled_down_instead_of_throwing(int width, int height)
	{
		Run(() =>
		{
			var brush = AlphaMask.FromPaint(width, height, cr =>
			{
				cr.SetSourceRGBA(1, 0, 0, 1);
				cr.Rectangle(0, 0, width, height);
				cr.Fill();
			});
			var masked = _c.CreateMaskBrush();
			masked.Source = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
			masked.Mask = brush;
			var sprite = Sprite(20, 20);
			sprite.Brush = masked;
			var middle = Read(sprite, 20, 20, 10, 10);
			Assert.True(middle.A > 250 && middle.B > 250, $"middle: {middle}");
		});
	}

	[Fact]
	public void The_alpha_mask_of_a_very_wide_Image_is_scaled_down_instead_of_throwing()
	{
		Run(() =>
		{
			const int width = CompositionDrawingSurface.MaxSide + 800;
			var bgra = new byte[width * 2 * 4];
			for (int i = 0; i < bgra.Length; i += 4)
			{
				bgra[i + 2] = 255;
				bgra[i + 3] = 255;
			}
			using var stream = new InMemoryRandomAccessStream();
			var encoder = BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream).GetAwaiter().GetResult();
			encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, width, 2, 96, 96, bgra);
			encoder.FlushAsync().GetAwaiter().GetResult();
			var bitmap = new BitmapImage();
			bitmap.SetSource(stream);
			var image = new Image { Source = bitmap, Stretch = Stretch.Fill };
			var masked = _c.CreateMaskBrush();
			masked.Source = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
			masked.Mask = image.GetAlphaMask();
			var sprite = Sprite(40, 20);
			sprite.Brush = masked;
			var middle = Read(sprite, 40, 20, 20, 10);
			Assert.True(middle.A > 250 && middle.B > 250, $"middle: {middle}");
		});
	}
}
