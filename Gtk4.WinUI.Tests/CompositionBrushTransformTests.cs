using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.Graphics.DirectX;
using Microsoft.UI.Composition;
using Windows.Graphics;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The transform properties of gradient brushes and clips, SnapToPixels and the magnify and minify halves of the
/// interpolation modes of a surface brush, read back from pixels.
/// </summary>
public class CompositionBrushTransformTests : GtkTestBase
{
	static readonly Color Red = Color.FromArgb(255, 255, 0, 0);
	static readonly Color Blue = Color.FromArgb(255, 0, 0, 255);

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

	SpriteVisual Sprite(int width, int height, CompositionBrush? brush = null)
	{
		var sprite = _c.CreateSpriteVisual();
		sprite.Size = new Vector2(width, height);
		if (brush != null)
			sprite.Brush = brush;
		return sprite;
	}

	CompositionLinearGradientBrush Linear()
	{
		var brush = _c.CreateLinearGradientBrush();
		brush.StartPoint = Vector2.Zero;
		brush.EndPoint = new Vector2(10, 0);
		brush.ColorStops.Add(_c.CreateColorGradientStop(0, Red));
		brush.ColorStops.Add(_c.CreateColorGradientStop(1, Blue));
		return brush;
	}

	// ---- gradients ---------------------------------------------------------------------------------------------

	[Fact]
	public void The_offset_of_a_linear_gradient_moves_it()
	{
		Run(() =>
		{
			var brush = Linear();
			var sprite = Sprite(30, 4, brush);
			var plain = Read(sprite, 30, 4, 15, 2);
			Assert.True(plain.B > 250 && plain.R < 5, $"past the end the colour is the last stop: {plain}");
			brush.Offset = new Vector2(10, 0);
			var start = Read(sprite, 30, 4, 5, 2);
			Assert.True(start.R > 250 && start.B < 5, $"before the moved start: {start}");
			var middle = Read(sprite, 30, 4, 15, 2);
			Assert.InRange(middle.R, 110, 145);
			Assert.InRange(middle.B, 110, 145);
		});
	}

	[Fact]
	public void The_scale_and_centre_of_a_linear_gradient_stretch_it_about_the_centre()
	{
		Run(() =>
		{
			var brush = Linear();
			brush.Scale = new Vector2(2, 1);
			var sprite = Sprite(30, 4, brush);
			// The gradient now spans x = 0..20: x = 10 is the middle, x = 15 three quarters of the way.
			var middle = Read(sprite, 30, 4, 10, 2);
			Assert.InRange(middle.R, 105, 150);
			var late = Read(sprite, 30, 4, 15, 2);
			Assert.InRange(late.B, 175, 205);
		});
	}

	[Fact]
	public void The_rotation_of_a_linear_gradient_turns_it()
	{
		Run(() =>
		{
			var brush = Linear();
			brush.RotationAngleInDegrees = 90;
			var sprite = Sprite(4, 30, brush);
			// Turned a quarter turn about the origin the gradient runs down: y = 5 is the middle, y = 15 is past the end.
			var middle = Read(sprite, 4, 30, 2, 5);
			Assert.InRange(middle.R, 105, 150);
			var end = Read(sprite, 4, 30, 2, 15);
			Assert.True(end.B > 250, $"past the end: {end}");
		});
	}

	[Fact]
	public void The_offset_of_a_radial_gradient_moves_its_centre()
	{
		Run(() =>
		{
			var brush = _c.CreateRadialGradientBrush();
			brush.EllipseCenter = new Vector2(5, 5);
			brush.EllipseRadius = new Vector2(5, 5);
			brush.ColorStops.Add(_c.CreateColorGradientStop(0, Red));
			brush.ColorStops.Add(_c.CreateColorGradientStop(1, Blue));
			var sprite = Sprite(40, 10, brush);
			Assert.True(Read(sprite, 40, 10, 5, 5).R > 200, "centre at the origin");
			Assert.True(Read(sprite, 40, 10, 25, 5).B > 250, "nothing of the gradient yet at x = 25");
			brush.Offset = new Vector2(20, 0);
			var moved = Read(sprite, 40, 10, 25, 5);
			Assert.True(moved.R > 200 && moved.B < 60, $"centre moved to x = 25: {moved}");
		});
	}

	// ---- clips -----------------------------------------------------------------------------------------------

	[Fact]
	public void The_offset_and_scale_of_a_clip_move_and_resize_it()
	{
		Run(() =>
		{
			var sprite = Sprite(60, 20, _c.CreateColorBrush(Red));
			var clip = _c.CreateRectangleClip(0, 0, 20, 20);
			sprite.Clip = clip;
			Assert.True(Read(sprite, 60, 20, 10, 10).A > 250, "inside the clip");
			Assert.True(Read(sprite, 60, 20, 40, 10).A < 5, "outside the clip");
			clip.Offset = new Vector2(30, 0);
			Assert.True(Read(sprite, 60, 20, 10, 10).A < 5, "the clip moved away");
			Assert.True(Read(sprite, 60, 20, 40, 10).A > 250, "the clip moved here");
			clip.Offset = Vector2.Zero;
			clip.Scale = new Vector2(2, 1);
			Assert.True(Read(sprite, 60, 20, 30, 10).A > 250, "scaled to 40 wide");
			Assert.True(Read(sprite, 60, 20, 50, 10).A < 5, "past the scaled clip");
		});
	}

	[Fact]
	public void The_rotation_of_a_clip_turns_it_about_its_centre_point()
	{
		Run(() =>
		{
			var sprite = Sprite(60, 60, _c.CreateColorBrush(Red));
			var clip = _c.CreateRectangleClip(0, 0, 40, 10);
			clip.CenterPoint = new Vector2(20, 5);
			clip.Offset = new Vector2(10, 20);
			sprite.Clip = clip;
			Assert.True(Read(sprite, 60, 60, 30, 25).A > 250, "the bar is lying");
			Assert.True(Read(sprite, 60, 60, 30, 45).A < 5, "nothing below the bar");
			clip.RotationAngleInDegrees = 90;
			Assert.True(Read(sprite, 60, 60, 30, 40).A > 250, "the bar is standing");
			Assert.True(Read(sprite, 60, 60, 12, 25).A < 5, "its old left end is clear");
		});
	}

	[Fact]
	public void The_transform_of_a_geometric_clip_applies_too()
	{
		Run(() =>
		{
			var geometry = _c.CreateRoundedRectangleGeometry();
			geometry.Size = new Vector2(20, 20);
			var sprite = Sprite(60, 20, _c.CreateColorBrush(Red));
			var clip = _c.CreateGeometricClip(geometry);
			clip.Offset = new Vector2(30, 0);
			sprite.Clip = clip;
			Assert.True(Read(sprite, 60, 20, 40, 10).A > 250, "the geometry moved");
			Assert.True(Read(sprite, 60, 20, 10, 10).A < 5, "and left its origin");
		});
	}

	// ---- surface brushes -------------------------------------------------------------------------------------

	CompositionDrawingSurface TwoPixels()
	{
		var surface = _c.CreateGraphicsDevice().CreateDrawingSurface2(new SizeInt32(2, 1),
			DirectXPixelFormat.B8G8R8A8UIntNormalized, DirectXAlphaMode.Premultiplied);
		surface.Draw(cr =>
		{
			cr.SetSourceRGBA(1, 0, 0, 1);
			cr.Rectangle(0, 0, 1, 1);
			cr.Fill();
			cr.SetSourceRGBA(0, 0, 1, 1);
			cr.Rectangle(1, 0, 1, 1);
			cr.Fill();
		});
		return surface;
	}

	[Fact]
	public void SnapToPixels_rounds_the_placement_of_the_image_to_a_whole_pixel()
	{
		Run(() =>
		{
			var brush = _c.CreateSurfaceBrush(TwoPixels());
			brush.Stretch = CompositionStretch.None;
			brush.HorizontalAlignmentRatio = 0;
			brush.VerticalAlignmentRatio = 0;
			brush.Offset = new Vector2(0.4f, 0);
			var sprite = Sprite(4, 1, brush);
			Assert.True(Read(sprite, 4, 1, 0, 0).A < 250, "unsnapped, the first pixel is partly covered");
			brush.SnapToPixels = true;
			var snapped = Read(sprite, 4, 1, 0, 0);
			Assert.True(snapped.A > 250 && snapped.R > 250, $"snapped to the pixel: {snapped}");
		});
	}

	[Theory]
	[InlineData(CompositionBitmapInterpolationMode.NearestNeighbor, true)]
	[InlineData(CompositionBitmapInterpolationMode.Linear, false)]
	[InlineData(CompositionBitmapInterpolationMode.MagNearestMinLinearMipLinear, true)]
	[InlineData(CompositionBitmapInterpolationMode.MagNearestMinNearestMipNearest, true)]
	[InlineData(CompositionBitmapInterpolationMode.MagLinearMinNearestMipNearest, false)]
	[InlineData(CompositionBitmapInterpolationMode.MagLinearMinLinearMipLinear, false)]
	public void A_magnified_image_is_sampled_with_the_magnify_half_of_the_mode(
		CompositionBitmapInterpolationMode mode, bool hardEdge)
	{
		Run(() =>
		{
			var brush = _c.CreateSurfaceBrush(TwoPixels());
			brush.BitmapInterpolationMode = mode;
			var sprite = Sprite(16, 2, brush);
			// The boundary between the two source pixels is at x = 8; x = 7 is its left neighbour.
			var pixel = Read(sprite, 16, 2, 7, 1);
			if (hardEdge)
				Assert.True(pixel.R > 250 && pixel.B < 5, $"a hard edge: {pixel}");
			else
				Assert.True(pixel.B > 10 && pixel.R < 250, $"blended with the neighbour: {pixel}");
		});
	}
}
