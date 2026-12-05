using System;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Imaging, surfaces, shadows and element transforms of the visuals lane, drawn on real GTK widgets and read back
/// from the rendered pixels.
/// </summary>
public class ImagingVisualsTests : GtkTestBase
{
	static readonly Color Red = Color.FromArgb(255, 255, 0, 0);
	static readonly Color Green = Color.FromArgb(255, 0, 255, 0);
	static readonly Color Blue = Color.FromArgb(255, 0, 0, 255);

	sealed class Scene : IDisposable
	{
		public Window Window = null!;
		public Border Element = null!;
		public Compositor Compositor = null!;

		public void Dispose() => Window.Close();
	}

	Scene Show(double width = 200, double height = 120)
	{
		var scene = new Scene
		{
			Element = new Border
			{
				Width = width, Height = height, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
			},
		};
		scene.Window = new Window { NoActivate = true, Content = scene.Element };
		scene.Window.Activate();
		scene.Compositor = scene.Window.Compositor;
		Assert.True(Pump(() => scene.Element.Peer.Widget.IsMapped && scene.Element.Peer.Widget.Width > 0), "not laid out");
		return scene;
	}

	static (WidgetPixels Pixels, int X, int Y) Snap(Scene scene)
	{
		Pump(() => false, 400);
		var pixels = WidgetPixels.Capture(scene.Window.Peer.Widget);
		Assert.True(scene.Element.Peer.Widget.ComputeBounds(scene.Window.Peer.Widget, out var bounds), "no bounds");
		return (pixels, (int)Math.Round(bounds.X), (int)Math.Round(bounds.Y));
	}

	static void AssertColor(Color expected, (byte A, byte R, byte G, byte B) actual, string what, int tolerance = 10)
	{
		Assert.True(Math.Abs(expected.R - actual.R) <= tolerance && Math.Abs(expected.G - actual.G) <= tolerance
			&& Math.Abs(expected.B - actual.B) <= tolerance,
			$"{what}: expected ({expected.R},{expected.G},{expected.B}) but was ({actual.R},{actual.G},{actual.B})");
	}

	static bool IsColor(Color expected, (byte A, byte R, byte G, byte B) c) =>
		Math.Abs(expected.R - c.R) <= 10 && Math.Abs(expected.G - c.G) <= 10 && Math.Abs(expected.B - c.B) <= 10;

	static InMemoryRandomAccessStream Png(byte[] bgra, uint width, uint height)
	{
		var stream = new InMemoryRandomAccessStream();
		var encoder = BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream).GetAwaiter().GetResult();
		encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, width, height, 96, 96, bgra);
		encoder.FlushAsync().GetAwaiter().GetResult();
		return stream;
	}

	/// <summary>A solid image of the colour, width x height.</summary>
	static byte[] Solid(Color c, int width, int height) =>
		Enumerable.Range(0, width * height).SelectMany(_ => new[] { c.B, c.G, c.R, c.A }).ToArray();

	static void RawBytes(InMemoryRandomAccessStream stream, byte[] bytes)
	{
		var s = System.IO.WindowsRuntimeStreamExtensions.AsStream(stream);
		s.Write(bytes, 0, bytes.Length);
		s.Flush();
	}

	// ---- UIElement transforms ---------------------------------------------------------------------------------

	[Fact]
	public void Scale_Rotation_and_CenterPoint_of_an_element_become_its_engine_transform()
	{
		Run(() =>
		{
			using var scene = Show();
			var element = scene.Element;
			Assert.Equal(Vector3.One, element.Scale);
			Assert.Equal(0f, element.Rotation);
			Assert.Equal(Vector3.Zero, element.CenterPoint);
			element.CenterPoint = new Vector3(100, 60, 0);
			element.Scale = new Vector3(2, 2, 1);
			var m = element.Peer.RenderTransform!.Value;
			Assert.Equal(2, m.M11, 3);
			Assert.Equal(-100, m.OffsetX, 3);
			element.Scale = Vector3.One;
			element.Rotation = 90;
			Assert.Equal(90f, element.Rotation, 2);
			m = element.Peer.RenderTransform!.Value;
			Assert.Equal(0, m.M11, 3);
			Assert.Equal(1, m.M12, 3);
			element.Rotation = 0;
			Assert.True(element.Peer.RenderTransform == null || element.Peer.RenderTransform.Value.IsIdentity);
		});
	}

	[Fact]
	public void TransformMatrix_and_RotationAxis_are_stored_and_the_matrix_translates()
	{
		Run(() =>
		{
			using var scene = Show();
			var element = scene.Element;
			element.RotationAxis = new Vector3(1, 0, 0);
			Assert.Equal(new Vector3(1, 0, 0), element.RotationAxis);
			element.TransformMatrix = Matrix4x4.CreateTranslation(12, 7, 0);
			var m = element.Peer.RenderTransform!.Value;
			Assert.Equal(12, m.OffsetX, 3);
			Assert.Equal(7, m.OffsetY, 3);
			Assert.Equal(Matrix4x4.CreateTranslation(12, 7, 0), element.TransformMatrix);
		});
	}

	[Fact]
	public void The_visual_transform_is_applied_after_the_RenderTransform_instead_of_being_dropped()
	{
		Run(() =>
		{
			using var scene = Show();
			var element = scene.Element;
			element.RenderTransform = new TranslateTransform { X = 10 };
			element.Scale = new Vector3(2, 2, 1);
			var m = element.Peer.RenderTransform!.Value;
			Assert.Equal(2, m.M11, 3);
			Assert.Equal(20, m.OffsetX, 3);
			element.Scale = Vector3.One;
			m = element.Peer.RenderTransform!.Value;
			Assert.Equal(1, m.M11, 3);
			Assert.Equal(10, m.OffsetX, 3);
			element.RenderTransform = null!;
			Assert.True(element.Peer.RenderTransform == null || element.Peer.RenderTransform.Value.IsIdentity);
		});
	}

	[Fact]
	public void A_scaled_element_covers_the_larger_area_in_the_rendered_pixels()
	{
		Run(() =>
		{
			using var scene = Show(50, 30);
			scene.Element.Background = new SolidColorBrush(Red);
			var (before, x, y) = Snap(scene);
			AssertColor(Red, before.At(x + 25, y + 15), "inside before");
			Assert.False(IsColor(Red, before.At(x + 75, y + 45)), "outside before");
			scene.Element.Scale = new Vector3(2, 2, 1);
			var (after, _, _) = Snap(scene);
			// A transformed element is drawn through a texture whose red is not exactly (255,0,0); only the area counts.
			var inside = after.At(x + 75, y + 45);
			Assert.True(inside.R > 200 && inside.G < 160, $"inside the scaled element was ({inside.R},{inside.G},{inside.B})");
			var outside = after.At(x + 110, y + 45);
			Assert.True(outside.G > 200, $"right of the scaled element was ({outside.R},{outside.G},{outside.B})");
		});
	}

	// ---- bitmaps ----------------------------------------------------------------------------------------------

	[Fact]
	public void A_WriteableBitmap_shows_the_pixels_written_to_its_buffer_after_Invalidate()
	{
		Run(() =>
		{
			var bitmap = new WriteableBitmap(1, 1);
			Assert.Equal(1, bitmap.PixelWidth);
			Assert.Equal(1, bitmap.PixelHeight);
			Assert.Equal(4u, bitmap.PixelBuffer.Length);
			Assert.Same(bitmap.PixelBuffer, bitmap.PixelBuffer);
			var image = new Image { Source = bitmap, Width = 40, Height = 40, Stretch = Stretch.Fill };
			var window = new Window { NoActivate = true, Content = image };
			window.Activate();
			try
			{
				Assert.True(Pump(() => image.Peer.Widget.IsMapped && image.Peer.Widget.Width > 0), "not laid out");
				new byte[] { 0, 0, 255, 255 }.CopyTo(bitmap.PixelBuffer);
				bitmap.Invalidate();
				Pump(() => false, 400);
				Assert.True(image.Peer.Widget.ComputeBounds(window.Peer.Widget, out var bounds));
				var pixels = WidgetPixels.Capture(window.Peer.Widget);
				AssertColor(Red, pixels.At((int)bounds.X + 20, (int)bounds.Y + 20), "red");

				new byte[] { 255, 0, 0, 255 }.CopyTo(bitmap.PixelBuffer);
				bitmap.Invalidate();
				Pump(() => false, 400);
				pixels = WidgetPixels.Capture(window.Peer.Widget);
				AssertColor(Blue, pixels.At((int)bounds.X + 20, (int)bounds.Y + 20), "blue after the second Invalidate");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_WriteableBitmap_with_a_bad_size_throws()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => new WriteableBitmap(0, 4));
		Assert.Throws<ArgumentOutOfRangeException>(() => new WriteableBitmap(4, -1));
	}

	[Fact]
	public void SetSource_decodes_a_PNG_into_a_BitmapImage_and_raises_ImageOpened()
	{
		Run(() =>
		{
			using var stream = Png(Solid(Red, 3, 2), 3, 2);
			var image = new BitmapImage();
			int opened = 0;
			image.ImageOpened += (s, e) => opened++;
			image.SetSource(stream);
			Assert.True(Pump(() => opened == 1), "ImageOpened was not raised");
			Assert.Equal(3, image.PixelWidth);
			Assert.Equal(2, image.PixelHeight);
		});
	}

	[Fact]
	public void SetSource_of_data_that_is_no_image_raises_ImageFailed_for_a_BitmapImage_and_throws_otherwise()
	{
		Run(() =>
		{
			var garbage = new InMemoryRandomAccessStream();
			var bytes = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
			RawBytes(garbage, bytes);
			var image = new BitmapImage();
			int failed = 0;
			image.ImageFailed += (s, e) => failed++;
			image.SetSource(garbage);
			Assert.True(Pump(() => failed == 1), "ImageFailed was not raised");
			Assert.Equal(0, image.PixelWidth);
			Assert.Throws<ArgumentException>(() => new WriteableBitmap(1, 1).SetSource(garbage));
		});
	}

	[Fact]
	public void SetSource_of_a_WriteableBitmap_takes_the_size_and_premultiplied_pixels_of_the_image()
	{
		Run(() =>
		{
			var half = Color.FromArgb(128, 0, 0, 255);
			using var stream = Png(Solid(half, 2, 2), 2, 2);
			var bitmap = new WriteableBitmap(10, 10);
			bitmap.SetSourceAsync(stream).GetAwaiter().GetResult();
			Assert.Equal(2, bitmap.PixelWidth);
			Assert.Equal(2, bitmap.PixelHeight);
			var pixels = bitmap.PixelBuffer.ToArray();
			Assert.Equal(16, pixels.Length);
			Assert.InRange((int)pixels[0], 126, 130);
			Assert.Equal(0, pixels[1]);
			Assert.Equal(0, pixels[2]);
			Assert.Equal(128, pixels[3]);
		});
	}

	[Fact]
	public void SetSourceAsync_of_garbage_faults_the_action()
	{
		Run(() =>
		{
			var garbage = new InMemoryRandomAccessStream();
			RawBytes(garbage, new byte[] { 9, 9, 9, 9 });
			Assert.Throws<ArgumentException>(() => new WriteableBitmap(1, 1).SetSourceAsync(garbage).GetAwaiter().GetResult());
		});
	}

	// ---- LoadedImageSurface and surface brushes --------------------------------------------------------------

	static LoadedImageSurface Load(IRandomAccessStream stream, global::Windows.Foundation.Size max = default)
	{
		var surface = LoadedImageSurface.StartLoadFromStream(stream, max);
		LoadedImageSourceLoadCompletedEventArgs? args = null;
		surface.LoadCompleted += (s, e) => args = e;
		Assert.True(Pump(() => args != null), "LoadCompleted was not raised");
		Assert.Equal(LoadedImageSourceLoadStatus.Success, args!.Status);
		return surface;
	}

	[Fact]
	public void LoadedImageSurface_loads_a_stream_and_reports_its_sizes()
	{
		Run(() =>
		{
			using var stream = Png(Solid(Red, 8, 4), 8, 4);
			var surface = Load(stream);
			Assert.Equal(new global::Windows.Foundation.Size(8, 4), surface.NaturalSize);
			Assert.Equal(new global::Windows.Foundation.Size(8, 4), surface.DecodedSize);
			surface.Dispose();
		});
	}

	[Fact]
	public void LoadedImageSurface_decodes_at_most_the_desired_size_keeping_the_aspect_ratio()
	{
		Run(() =>
		{
			using var stream = Png(Solid(Red, 8, 4), 8, 4);
			var surface = Load(stream, new global::Windows.Foundation.Size(4, 4));
			Assert.Equal(new global::Windows.Foundation.Size(8, 4), surface.NaturalSize);
			Assert.Equal(new global::Windows.Foundation.Size(4, 2), surface.DecodedSize);
		});
	}

	[Fact]
	public void LoadedImageSurface_reports_InvalidFormat_for_garbage_and_Other_for_a_missing_file()
	{
		Run(() =>
		{
			var garbage = new InMemoryRandomAccessStream();
			RawBytes(garbage, new byte[] { 1, 2, 3, 4, 5 });
			var bad = LoadedImageSurface.StartLoadFromStream(garbage);
			var missing = LoadedImageSurface.StartLoadFromUri(new Uri("ms-appx:///does-not-exist.png"));
			LoadedImageSourceLoadStatus? badStatus = null, missingStatus = null;
			bad.LoadCompleted += (s, e) => badStatus = e.Status;
			missing.LoadCompleted += (s, e) => missingStatus = e.Status;
			Assert.True(Pump(() => badStatus != null && missingStatus != null), "LoadCompleted was not raised");
			Assert.Equal(LoadedImageSourceLoadStatus.InvalidFormat, badStatus);
			Assert.Equal(LoadedImageSourceLoadStatus.Other, missingStatus);
			Assert.Equal(default, bad.NaturalSize);
		});
	}

	[Fact]
	public void A_surface_brush_draws_a_loaded_image_stretched_to_the_visual()
	{
		Run(() =>
		{
			using var scene = Show();
			using var stream = Png(Solid(Red, 4, 4), 4, 4);
			var brush = scene.Compositor.CreateSurfaceBrush(Load(stream));
			Assert.Equal(CompositionStretch.Fill, brush.Stretch);
			var sprite = scene.Compositor.CreateSpriteVisual();
			sprite.Brush = brush;
			sprite.Size = new Vector2(80, 40);
			sprite.Offset = new Vector3(20, 10, 0);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);
			var (pixels, x, y) = Snap(scene);
			AssertColor(Red, pixels.At(x + 22, y + 12), "top left of the sprite");
			AssertColor(Red, pixels.At(x + 98, y + 48), "bottom right of the sprite");
			Assert.False(IsColor(Red, pixels.At(x + 110, y + 30)), "right of the sprite");
		});
	}

	[Fact]
	public void The_stretch_and_alignment_ratios_place_the_image_in_the_visual()
	{
		Run(() =>
		{
			using var scene = Show();
			using var stream = Png(Solid(Red, 4, 4), 4, 4);
			var brush = scene.Compositor.CreateSurfaceBrush(Load(stream));
			brush.Stretch = CompositionStretch.Uniform;
			brush.HorizontalAlignmentRatio = 0f;
			var sprite = scene.Compositor.CreateSpriteVisual();
			sprite.Brush = brush;
			sprite.Size = new Vector2(80, 40);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);
			var (left, x, y) = Snap(scene);
			AssertColor(Red, left.At(x + 20, y + 20), "uniform square at the left");
			Assert.False(IsColor(Red, left.At(x + 60, y + 20)), "empty right part");

			brush.HorizontalAlignmentRatio = 1f;
			var (right, _, _) = Snap(scene);
			AssertColor(Red, right.At(x + 60, y + 20), "uniform square at the right");
			Assert.False(IsColor(Red, right.At(x + 20, y + 20)), "empty left part");

			brush.HorizontalAlignmentRatio = 0.5f;
			brush.Stretch = CompositionStretch.None;
			var (none, _, _) = Snap(scene);
			AssertColor(Red, none.At(x + 40, y + 20), "4 px square in the middle");
			Assert.False(IsColor(Red, none.At(x + 20, y + 20)), "outside the 4 px square");
		});
	}

	[Fact]
	public void The_brush_transform_scales_and_offsets_the_stretched_image()
	{
		Run(() =>
		{
			using var scene = Show();
			using var stream = Png(Solid(Red, 4, 4), 4, 4);
			var brush = scene.Compositor.CreateSurfaceBrush(Load(stream));
			brush.Stretch = CompositionStretch.None;
			brush.HorizontalAlignmentRatio = 0f;
			brush.VerticalAlignmentRatio = 0f;
			brush.Scale = new Vector2(10, 10);
			brush.Offset = new Vector2(50, 0);
			var sprite = scene.Compositor.CreateSpriteVisual();
			sprite.Brush = brush;
			sprite.Size = new Vector2(120, 60);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);
			var (pixels, x, y) = Snap(scene);
			AssertColor(Red, pixels.At(x + 70, y + 20), "inside the 40 px square at 50");
			Assert.False(IsColor(Red, pixels.At(x + 30, y + 20)), "left of it");
			Assert.False(IsColor(Red, pixels.At(x + 110, y + 20)), "right of it");
		});
	}

	[Fact]
	public void A_mask_brush_paints_the_source_where_the_mask_has_alpha()
	{
		Run(() =>
		{
			using var scene = Show();
			var maskPixels = new byte[] { 255, 255, 255, 255, 0, 0, 0, 0 };
			using var stream = Png(maskPixels, 2, 1);
			var maskSurface = scene.Compositor.CreateSurfaceBrush(Load(stream));
			maskSurface.BitmapInterpolationMode = CompositionBitmapInterpolationMode.NearestNeighbor;
			var mask = scene.Compositor.CreateMaskBrush();
			mask.Source = scene.Compositor.CreateColorBrush(Red);
			mask.Mask = maskSurface;
			var sprite = scene.Compositor.CreateSpriteVisual();
			sprite.Brush = mask;
			sprite.Size = new Vector2(100, 40);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);
			var (pixels, x, y) = Snap(scene);
			AssertColor(Red, pixels.At(x + 25, y + 20), "left half (opaque mask)");
			Assert.False(IsColor(Red, pixels.At(x + 75, y + 20)), "right half (transparent mask)");
		});
	}

	[Fact]
	public void A_visual_surface_shows_a_visual_tree_through_a_surface_brush()
	{
		Run(() =>
		{
			using var scene = Show();
			var source = scene.Compositor.CreateContainerVisual();
			source.Size = new Vector2(20, 20);
			var green = scene.Compositor.CreateSpriteVisual();
			green.Brush = scene.Compositor.CreateColorBrush(Green);
			green.Size = new Vector2(10, 20);
			source.Children.InsertAtTop(green);
			var surface = scene.Compositor.CreateVisualSurface();
			surface.SourceVisual = source;
			surface.SourceSize = new Vector2(20, 20);
			var brush = scene.Compositor.CreateSurfaceBrush(surface);
			brush.Stretch = CompositionStretch.Fill;
			var sprite = scene.Compositor.CreateSpriteVisual();
			sprite.Brush = brush;
			sprite.Size = new Vector2(100, 40);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);
			var (pixels, x, y) = Snap(scene);
			AssertColor(Green, pixels.At(x + 20, y + 20), "left half is the green sprite");
			Assert.False(IsColor(Green, pixels.At(x + 80, y + 20)), "right half is empty");
			Assert.Equal(new Vector2(20, 20), surface.SourceSize);
		});
	}

	[Fact]
	public void A_surface_brush_repaints_when_the_image_finishes_loading()
	{
		Run(() =>
		{
			using var scene = Show();
			using var stream = Png(Solid(Red, 2, 2), 2, 2);
			var surface = LoadedImageSurface.StartLoadFromStream(stream);
			var brush = scene.Compositor.CreateSurfaceBrush(surface);
			var sprite = scene.Compositor.CreateSpriteVisual();
			sprite.Brush = brush;
			sprite.Size = new Vector2(60, 40);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);
			Pump(() => false, 300);
			var (pixels, x, y) = Snap(scene);
			AssertColor(Red, pixels.At(x + 30, y + 20), "loaded before the first paint");
			surface.Dispose();
			brush.Surface = null!;
			var (cleared, _, _) = Snap(scene);
			Assert.False(IsColor(Red, cleared.At(x + 30, y + 20)), "cleared surface");
		});
	}

	// ---- XamlCompositionBrushBase ----------------------------------------------------------------------------

	sealed class BlueBrush : XamlCompositionBrushBase
	{
		public int Connected;

		protected override void OnConnected()
		{
			Connected++;
			CompositionBrush = CompositionTarget.GetCompositorForCurrentThread().CreateColorBrush(Blue);
		}
	}

	sealed class IdleBrush : XamlCompositionBrushBase
	{
	}

	[Fact]
	public void A_XamlCompositionBrushBase_paints_a_shape_with_its_composition_brush()
	{
		Run(() =>
		{
			var brush = new BlueBrush();
			var rect = new Rectangle { Width = 60, Height = 40, Fill = brush, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top };
			var window = new Window { NoActivate = true, Content = rect };
			window.Activate();
			try
			{
				Assert.True(Pump(() => rect.Peer.Widget.IsMapped && rect.Peer.Widget.Width > 0), "not laid out");
				Pump(() => false, 400);
				Assert.Equal(1, brush.Connected);
				Assert.True(rect.Peer.Widget.ComputeBounds(window.Peer.Widget, out var b));
				var pixels = WidgetPixels.Capture(window.Peer.Widget);
				AssertColor(Blue, pixels.At((int)b.X + 30, (int)b.Y + 20), "composition brush");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_XamlCompositionBrushBase_without_a_composition_brush_paints_its_fallback_colour()
	{
		Run(() =>
		{
			var brush = new IdleBrush { FallbackColor = Green };
			var rect = new Rectangle { Width = 60, Height = 40, Fill = brush, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top };
			var window = new Window { NoActivate = true, Content = rect };
			window.Activate();
			try
			{
				Assert.True(Pump(() => rect.Peer.Widget.IsMapped && rect.Peer.Widget.Width > 0), "not laid out");
				Pump(() => false, 400);
				Assert.True(rect.Peer.Widget.ComputeBounds(window.Peer.Widget, out var b));
				var pixels = WidgetPixels.Capture(window.Peer.Widget);
				AssertColor(Green, pixels.At((int)b.X + 30, (int)b.Y + 20), "fallback colour");
			}
			finally
			{
				window.Close();
			}
		});
	}

	// ---- RadialGradientBrush.InterpolationSpace --------------------------------------------------------------

	[Fact]
	public void InterpolationSpace_other_than_sRGB_blends_each_segment_in_that_space()
	{
		Run(() =>
		{
			var brush = new RadialGradientBrush();
			brush.GradientStops.Add(new GradientStop { Color = Red, Offset = 0 });
			brush.GradientStops.Add(new GradientStop { Color = Blue, Offset = 1 });
			Assert.Equal(CompositionColorSpace.Auto, brush.InterpolationSpace);
			var peer = (System.Windows.Media.RadialGradientBrush)brush.ToWpfBrush()!;
			Assert.Equal(2, peer.GradientStops.Count);

			brush.InterpolationSpace = CompositionColorSpace.RgbLinear;
			Assert.Equal(17, peer.GradientStops.Count);
			var middle = peer.GradientStops[8].Color;
			// Linear light blends red and blue to about 188, where sRGB gives 128.
			Assert.InRange((int)middle.R, 170, 200);
			Assert.InRange((int)middle.B, 170, 200);

			brush.InterpolationSpace = CompositionColorSpace.Rgb;
			Assert.Equal(2, peer.GradientStops.Count);
		});
	}

	// ---- ThemeShadow and transitions --------------------------------------------------------------------------

	[Fact]
	public void A_ThemeShadow_draws_a_shadow_below_an_element_that_has_depth()
	{
		Run(() =>
		{
			using var scene = Show(80, 60);
			scene.Element.Margin = new Thickness(40);
			scene.Element.Background = new SolidColorBrush(Red);
			var (flat, x, y) = Snap(scene);
			var below = flat.At(x + 40, y + 60 + 5);

			scene.Element.Shadow = new ThemeShadow();
			Assert.Null(scene.Element.Peer.Effect);
			scene.Element.Translation = new Vector3(0, 0, 32);
			Assert.NotNull(scene.Element.Peer.Effect);
			var (shadowed, _, _) = Snap(scene);
			var after = shadowed.At(x + 40, y + 60 + 5);
			Assert.True(after.R + after.G + after.B < below.R + below.G + below.B - 15,
				$"the pixel below was ({below.R},{below.G},{below.B}) and became ({after.R},{after.G},{after.B})");

			scene.Element.Translation = Vector3.Zero;
			Assert.Null(scene.Element.Peer.Effect);
			scene.Element.Translation = new Vector3(0, 0, 32);
			scene.Element.Shadow = null!;
			Assert.Null(scene.Element.Peer.Effect);
		});
	}

	[Fact]
	public void ThemeShadow_receivers_hold_their_elements_weakly()
	{
		var shadow = new ThemeShadow();
		var element = new Border();
		shadow.Receivers.Add(element);
		Assert.Single(shadow.Receivers);
		Assert.Same(element, shadow.Receivers[0]);
		Assert.True(shadow.Receivers.Contains(element));
		Assert.True(shadow.Receivers.Remove(element));
		Assert.Empty(shadow.Receivers);
		Assert.Throws<ArgumentNullException>(() => shadow.Receivers.Add(null!));
		GC.KeepAlive(element);

		AddTemporaryReceiver(shadow);
		for (int i = 0; i < 3 && shadow.Receivers.Count != 0; i++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
		}
		Assert.Equal(0, shadow.Receivers.Count);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	static void AddTemporaryReceiver(ThemeShadow shadow) => shadow.Receivers.Add(new Border());

	[Fact]
	public void Changing_the_visual_transform_keeps_one_composed_group_on_an_element_with_a_RenderTransform()
	{
		Run(() =>
		{
			using var scene = Show();
			var element = scene.Element;
			element.RenderTransform = new TranslateTransform { X = 10 };
			element.Scale = new Vector3(2, 2, 1);
			var group = Assert.IsType<System.Windows.Media.TransformGroup>(element.Peer.RenderTransform);
			for (int i = 1; i <= 20; i++)
				element.Rotation = i;
			Assert.Same(group, element.Peer.RenderTransform);
			Assert.Equal(2, group.Children.Count);
			element.Scale = Vector3.One;
			element.Rotation = 0;
			Assert.Equal(10, element.Peer.RenderTransform!.Value.OffsetX, 3);
		});
	}

	[Fact]
	public void A_CompositionVisualSurface_that_paints_itself_does_not_recurse()
	{
		Run(() =>
		{
			using var scene = Show();
			var compositor = scene.Compositor;
			var surface = compositor.CreateVisualSurface();
			var sprite = compositor.CreateSpriteVisual();
			sprite.Size = new Vector2(40, 40);
			sprite.Brush = compositor.CreateSurfaceBrush(surface);
			surface.SourceVisual = sprite;
			ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);
			Snap(scene);
		});
	}
	[Fact]
	public void An_EntranceThemeTransition_slides_and_fades_in_an_element_that_loads()
	{
		Run(() =>
		{
			AnimationClock.Manual = true;
			try
			{
				var entrance = new EntranceThemeTransition { FromVerticalOffset = 100, FromHorizontalOffset = 20 };
				Assert.True(entrance.IsStaggeringEnabled);
				var element = new Border { Width = 60, Height = 40, Background = new SolidColorBrush(Red),
					HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
				element.Transitions = new TransitionCollection { entrance };
				var window = new Window { NoActivate = true, Content = element };
				window.Activate();
				try
				{
					Assert.True(Pump(() => element.IsLoaded && element.Translation.Y > 0), "the entrance did not start");
					Assert.Equal(100f, element.Translation.Y, 1);
					Assert.Equal(20f, element.Translation.X, 1);
					Assert.Equal(0.0, element.Peer.Opacity, 2);
					AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
					Assert.Equal(Vector3.Zero, element.Translation);
					Assert.Equal(1.0, element.Peer.Opacity, 2);
				}
				finally
				{
					window.Close();
				}
			}
			finally
			{
				AnimationClock.Manual = false;
			}
		});
	}

	[Fact]
	public void An_EntranceThemeTransition_keeps_the_Translation_and_the_ThemeShadow_of_the_element()
	{
		Run(() =>
		{
			AnimationClock.Manual = true;
			try
			{
				var element = new Border { Width = 60, Height = 40, Background = new SolidColorBrush(Red),
					HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
					Shadow = new ThemeShadow(), Translation = new Vector3(5, 0, 32) };
				element.Transitions = new TransitionCollection { new EntranceThemeTransition { FromVerticalOffset = 50 } };
				var window = new Window { NoActivate = true, Content = element };
				window.Activate();
				try
				{
					Assert.True(Pump(() => element.IsLoaded && element.Translation.Y > 0), "the entrance did not start");
					AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
					Assert.Equal(new Vector3(5, 0, 32), element.Translation);
					Assert.NotNull(element.Peer.Effect);
				}
				finally
				{
					window.Close();
				}
			}
			finally
			{
				AnimationClock.Manual = false;
			}
		});
	}
	[Fact]
	public void Entrance_and_continuum_transitions_keep_their_properties()
	{
		var entrance = new EntranceThemeTransition();
		Assert.Equal(0, entrance.FromHorizontalOffset);
		Assert.Equal(140, entrance.FromVerticalOffset);
		var continuum = new ContinuumNavigationTransitionInfo();
		var exit = new Border();
		continuum.ExitElement = exit;
		Assert.Same(exit, continuum.ExitElement);
		ContinuumNavigationTransitionInfo.SetIsExitElement(exit, true);
		Assert.True(ContinuumNavigationTransitionInfo.GetIsExitElement(exit));
		Assert.False(ContinuumNavigationTransitionInfo.GetIsEntranceElement(exit));
		ContinuumNavigationTransitionInfo.SetIsEntranceElement(exit, true);
		Assert.True(ContinuumNavigationTransitionInfo.GetIsEntranceElement(exit));
		var list = new ListView();
		ContinuumNavigationTransitionInfo.SetExitElementContainer(list, true);
		Assert.True(ContinuumNavigationTransitionInfo.GetExitElementContainer(list));
	}

	// ---- CompositionTarget ------------------------------------------------------------------------------------

	[Fact]
	public void CompositionTarget_raises_Rendering_and_Rendered_once_per_frame_while_subscribed()
	{
		Run(() =>
		{
			var times = new System.Collections.Generic.List<TimeSpan>();
			var durations = new System.Collections.Generic.List<TimeSpan>();
			EventHandler<object> rendering = (s, e) => times.Add(((Microsoft.UI.Xaml.Media.RenderingEventArgs)e).RenderingTime);
			EventHandler<RenderedEventArgs> rendered = (s, e) => durations.Add(e.FrameDuration);
			CompositionTarget.Rendering += rendering;
			CompositionTarget.Rendered += rendered;
			try
			{
				Assert.True(Pump(() => times.Count >= 3 && durations.Count >= 3), "no frames");
				Assert.True(times[2] > times[0], "the rendering time did not advance");
				Assert.True(durations[2] > TimeSpan.Zero, "the frame duration is empty");
			}
			finally
			{
				CompositionTarget.Rendering -= rendering;
				CompositionTarget.Rendered -= rendered;
			}
			int count = times.Count;
			Pump(() => false, 200);
			Assert.Equal(count, times.Count);
			Assert.Same(CompositionTarget.GetCompositorForCurrentThread(), CompositionTarget.GetCompositorForCurrentThread());
		});
	}
}
