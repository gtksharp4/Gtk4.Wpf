using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.UI.Composition;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>The shadow, layer, clip, redirect and brush additions of the composition layer, read back from pixels.</summary>
public class CompositionEffectsTests : GtkTestBase
{
	static readonly Color Red = Color.FromArgb(255, 255, 0, 0);
	static readonly Color Green = Color.FromArgb(255, 0, 255, 0);
	static readonly Color Blue = Color.FromArgb(255, 0, 0, 255);
	static readonly Color Black = Color.FromArgb(255, 0, 0, 0);

	readonly Compositor _c = new Compositor();

	/// <summary>The (premultiplied) pixels of a tree painted the way the host paints it.</summary>
	sealed class Bitmap
	{
		readonly byte[] _data;
		readonly int _width;

		public Bitmap(Visual root, int width, int height)
		{
			_width = width;
			using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, width, height);
			using (var cr = new Cairo.Context(surface))
				CompositionRenderer.Paint(root, cr, width, height);
			surface.Flush();
			_data = new byte[width * height * 4];
			for (int y = 0; y < height; y++)
				Marshal.Copy(surface.DataPtr + y * surface.Stride, _data, y * width * 4, width * 4);
		}

		public (int A, int R, int G, int B) At(int x, int y)
		{
			int i = (y * _width + x) * 4;
			return (_data[i + 3], _data[i + 2], _data[i + 1], _data[i]);
		}
	}

	ContainerVisual Root(params Visual[] children)
	{
		var root = _c.CreateContainerVisual();
		foreach (var child in children)
			root.Children.InsertAtTop(child);
		return root;
	}

	SpriteVisual Sprite(float x, float y, float width, float height, Color? color = null)
	{
		var sprite = _c.CreateSpriteVisual();
		sprite.Offset = new Vector3(x, y, 0);
		sprite.Size = new Vector2(width, height);
		if (color != null)
			sprite.Brush = _c.CreateColorBrush(color.Value);
		return sprite;
	}

	static void Near((int A, int R, int G, int B) actual, int a, int r, int g, int b, int tolerance, string what)
	{
		Assert.True(Math.Abs(actual.A - a) <= tolerance && Math.Abs(actual.R - r) <= tolerance
			&& Math.Abs(actual.G - g) <= tolerance && Math.Abs(actual.B - b) <= tolerance,
			$"{what}: expected ({a},{r},{g},{b}) but was ({actual.A},{actual.R},{actual.G},{actual.B})");
	}

	// ---- shadows ---------------------------------------------------------------------------------------------

	[Fact]
	public void A_drop_shadow_has_the_documented_defaults_and_is_made_by_the_compositor()
	{
		var shadow = _c.CreateDropShadow();
		Assert.Equal(9f, shadow.BlurRadius);
		Assert.Equal(Black, shadow.Color);
		Assert.Equal(Vector3.Zero, shadow.Offset);
		Assert.Equal(1f, shadow.Opacity);
		Assert.Null(shadow.Mask);
		Assert.Equal(CompositionDropShadowSourcePolicy.Default, shadow.SourcePolicy);
		Assert.IsAssignableFrom<CompositionShadow>(shadow);
		Assert.Null(_c.CreateSpriteVisual().Shadow);
		Assert.Null(_c.CreateLayerVisual().Shadow);
	}

	[Fact]
	public void An_unblurred_shadow_is_the_offset_rectangle_of_the_sprite_in_the_shadow_colour_under_the_brush()
	{
		Run(() =>
		{
			var sprite = Sprite(20, 20, 40, 30, Red);
			sprite.Shadow = new Func<DropShadow>(() =>
			{
				var s = _c.CreateDropShadow();
				s.BlurRadius = 0;
				s.Color = Blue;
				s.Offset = new Vector3(15, 10, 0);
				return s;
			})();
			var bitmap = new Bitmap(Root(sprite), 120, 100);
			Near(bitmap.At(30, 30), 255, 255, 0, 0, 2, "the brush stays on top of the shadow");
			Near(bitmap.At(70, 55), 255, 0, 0, 255, 2, "the shadow right of and below the sprite");
			Near(bitmap.At(74, 59), 255, 0, 0, 255, 2, "the shadow's last pixels");
			Near(bitmap.At(80, 55), 0, 0, 0, 0, 0, "right of the shadow");
			Near(bitmap.At(25, 62), 0, 0, 0, 0, 0, "left of the shadow, below the sprite");
		});
	}

	[Fact]
	public void Opacity_and_the_alpha_of_the_colour_scale_the_shadow()
	{
		Run(() =>
		{
			var sprite = Sprite(10, 10, 40, 40);
			var shadow = _c.CreateDropShadow();
			shadow.BlurRadius = 0;
			shadow.Color = Color.FromArgb(255, 255, 0, 0);
			shadow.Opacity = 0.5f;
			sprite.Shadow = shadow;
			Near(new Bitmap(Root(sprite), 60, 60).At(30, 30), 128, 128, 0, 0, 2, "half opacity");
			shadow.Opacity = 1f;
			shadow.Color = Color.FromArgb(64, 255, 0, 0);
			Near(new Bitmap(Root(sprite), 60, 60).At(30, 30), 64, 64, 0, 0, 2, "a colour with alpha 64");
		});
	}

	[Fact]
	public void The_blur_radius_spreads_the_shadow_past_the_rectangle_as_a_gaussian_of_half_the_radius()
	{
		Run(() =>
		{
			var sprite = Sprite(60, 60, 80, 80);
			var shadow = _c.CreateDropShadow();
			shadow.BlurRadius = 20;
			sprite.Shadow = shadow;
			var bitmap = new Bitmap(Root(sprite), 200, 200);
			int middle = 100;
			// At the edge the blurred step is at one half.
			Assert.InRange(bitmap.At(60, middle).A, 112, 144);
			Assert.InRange(bitmap.At(139, middle).A, 112, 144);
			// A sigma of 10 puts one sigma outside the edge at 16 percent and one inside at 84 percent.
			Assert.InRange(bitmap.At(50, middle).A, 25, 60);
			Assert.InRange(bitmap.At(70, middle).A, 195, 230);
			// Three sigma outside the edge nothing is left; deep inside it is solid.
			Assert.InRange(bitmap.At(25, middle).A, 0, 4);
			Assert.InRange(bitmap.At(100, middle).A, 253, 255);
			// The corner is the product of the two edges, a quarter.
			Assert.InRange(bitmap.At(60, 60).A, 50, 80);
			Near(bitmap.At(55, middle), bitmap.At(55, middle).A, 0, 0, 0, 0, "the shadow is black");
		});
	}

	[Fact]
	public void The_blur_extent_is_symmetric_so_the_shadow_does_not_shift()
	{
		Run(() =>
		{
			var sprite = Sprite(60, 60, 80, 80);
			var shadow = _c.CreateDropShadow();
			shadow.BlurRadius = 12;
			sprite.Shadow = shadow;
			var bitmap = new Bitmap(Root(sprite), 200, 200);
			Assert.InRange(Math.Abs(bitmap.At(55, 100).A - bitmap.At(144, 100).A), 0, 3);
			Assert.InRange(Math.Abs(bitmap.At(100, 55).A - bitmap.At(100, 144).A), 0, 3);
		});
	}

	[Fact]
	public void A_mask_gives_the_shadow_its_shape_and_alpha()
	{
		Run(() =>
		{
			var sprite = Sprite(10, 10, 40, 40);
			var shadow = _c.CreateDropShadow();
			shadow.BlurRadius = 0;
			shadow.Mask = _c.CreateColorBrush(Color.FromArgb(128, 0, 0, 0));
			sprite.Shadow = shadow;
			Near(new Bitmap(Root(sprite), 60, 60).At(30, 30), 128, 0, 0, 0, 2, "the mask alpha");
		});
	}

	[Fact]
	public void The_source_policy_chooses_between_the_rectangle_and_the_alpha_of_the_brush()
	{
		Run(() =>
		{
			var half = Color.FromArgb(128, 0, 0, 255);
			var withBrush = Sprite(10, 10, 40, 40, half);
			var shadow = _c.CreateDropShadow();
			shadow.BlurRadius = 0;
			shadow.Offset = new Vector3(60, 0, 0);
			withBrush.Shadow = shadow;
			Near(new Bitmap(Root(withBrush), 120, 60).At(90, 30), 255, 0, 0, 0, 2, "the rectangle by default");
			shadow.SourcePolicy = CompositionDropShadowSourcePolicy.InheritFromVisualContent;
			Near(new Bitmap(Root(withBrush), 120, 60).At(90, 30), 128, 0, 0, 0, 2, "the alpha of the brush");
			withBrush.Brush = null!;
			Near(new Bitmap(Root(withBrush), 120, 60).At(90, 30), 0, 0, 0, 0, 0, "no brush, no shadow");
		});
	}

	[Fact]
	public void A_layer_visual_casts_one_shadow_of_the_shape_of_its_children()
	{
		Run(() =>
		{
			var layer = _c.CreateLayerVisual();
			layer.Size = new Vector2(120, 60);
			layer.Children.InsertAtTop(Sprite(0, 0, 20, 20, Red));
			layer.Children.InsertAtTop(Sprite(60, 30, 20, 20, Green));
			var shadow = _c.CreateDropShadow();
			shadow.BlurRadius = 0;
			shadow.Color = Blue;
			shadow.Offset = new Vector3(30, 0, 0);
			layer.Shadow = shadow;
			var bitmap = new Bitmap(Root(layer), 140, 60);
			Near(bitmap.At(10, 10), 255, 255, 0, 0, 2, "the first child");
			Near(bitmap.At(70, 40), 255, 0, 255, 0, 2, "the second child");
			Near(bitmap.At(40, 10), 255, 0, 0, 255, 2, "the shadow of the first child, 30 px to the right");
			Near(bitmap.At(100, 40), 255, 0, 0, 255, 2, "the shadow of the second child");
			Near(bitmap.At(40, 40), 0, 0, 0, 0, 0, "no shadow where there is no child");
			Near(bitmap.At(100, 10), 0, 0, 0, 0, 0, "no shadow of the bounding box");
		});
	}

	[Fact]
	public void A_layer_visual_without_a_shadow_just_draws_its_children()
	{
		Run(() =>
		{
			var layer = _c.CreateLayerVisual();
			layer.Offset = new Vector3(5, 5, 0);
			layer.Size = new Vector2(30, 30);
			layer.Children.InsertAtTop(Sprite(0, 0, 20, 20, Red));
			Near(new Bitmap(Root(layer), 40, 40).At(10, 10), 255, 255, 0, 0, 2, "child");
		});
	}

	// ---- clips -----------------------------------------------------------------------------------------------

	[Fact]
	public void A_rectangle_clip_cuts_the_visual_to_its_rectangle_and_rounds_the_corners()
	{
		Run(() =>
		{
			var sprite = Sprite(0, 0, 100, 100, Red);
			sprite.Clip = _c.CreateRectangleClip(10, 10, 90, 90, new Vector2(30, 30), new Vector2(30, 30),
				new Vector2(30, 30), new Vector2(30, 30));
			var bitmap = new Bitmap(Root(sprite), 100, 100);
			Near(bitmap.At(50, 50), 255, 255, 0, 0, 2, "centre");
			Near(bitmap.At(50, 11), 255, 255, 0, 0, 2, "inside the top edge");
			Near(bitmap.At(5, 50), 0, 0, 0, 0, 0, "left of the rectangle");
			Near(bitmap.At(12, 12), 0, 0, 0, 0, 0, "the rounded corner is cut");
			Near(bitmap.At(95, 95), 0, 0, 0, 0, 0, "outside");
			// The corner arc passes 30 * (1 - cos 45) = 8.8 px in from the corner along the diagonal.
			Near(bitmap.At(20, 20), 255, 255, 0, 0, 2, "just inside the corner arc");
		});
	}

	[Fact]
	public void A_rectangle_clip_with_unequal_radii_rounds_each_corner_on_its_own()
	{
		Run(() =>
		{
			var sprite = Sprite(0, 0, 100, 100, Red);
			var clip = _c.CreateRectangleClip();
			clip.Left = 0;
			clip.Top = 0;
			clip.Right = 100;
			clip.Bottom = 100;
			clip.TopLeftRadius = new Vector2(40, 40);
			sprite.Clip = clip;
			var bitmap = new Bitmap(Root(sprite), 100, 100);
			Near(bitmap.At(2, 2), 0, 0, 0, 0, 0, "the rounded top left");
			Near(bitmap.At(97, 2), 255, 255, 0, 0, 2, "the square top right");
			Near(bitmap.At(2, 97), 255, 255, 0, 0, 2, "the square bottom left");
			Near(bitmap.At(97, 97), 255, 255, 0, 0, 2, "the square bottom right");
		});
	}

	[Fact]
	public void Radii_larger_than_the_rectangle_are_reduced_to_fit()
	{
		Run(() =>
		{
			var sprite = Sprite(0, 0, 100, 100, Red);
			sprite.Clip = _c.CreateRectangleClip(0, 0, 100, 100, new Vector2(500, 500), new Vector2(500, 500),
				new Vector2(500, 500), new Vector2(500, 500));
			var bitmap = new Bitmap(Root(sprite), 100, 100);
			Near(bitmap.At(50, 50), 255, 255, 0, 0, 2, "an ellipse fills the middle");
			Near(bitmap.At(3, 3), 0, 0, 0, 0, 0, "and not the corner");
		});
	}

	[Fact]
	public void A_geometric_clip_cuts_the_visual_to_the_outline_of_a_geometry()
	{
		Run(() =>
		{
			var sprite = Sprite(0, 0, 100, 100, Red);
			var ellipse = _c.CreateEllipseGeometry();
			ellipse.Center = new Vector2(50, 50);
			ellipse.Radius = new Vector2(30, 30);
			sprite.Clip = _c.CreateGeometricClip(ellipse);
			var bitmap = new Bitmap(Root(sprite), 100, 100);
			Near(bitmap.At(50, 50), 255, 255, 0, 0, 2, "inside the ellipse");
			Near(bitmap.At(10, 10), 0, 0, 0, 0, 0, "outside");
			Near(bitmap.At(50, 85), 0, 0, 0, 0, 0, "below the ellipse");
		});
	}

	[Fact]
	public void A_geometric_clip_with_a_view_box_maps_the_geometry_onto_the_visual()
	{
		Run(() =>
		{
			var sprite = Sprite(0, 0, 200, 200, Red);
			var rectangle = _c.CreateRectangleGeometry();
			rectangle.Size = new Vector2(50, 50);
			var clip = _c.CreateGeometricClip(rectangle);
			var box = _c.CreateViewBox();
			box.Size = new Vector2(100, 100);
			box.Stretch = CompositionStretch.Uniform;
			clip.ViewBox = box;
			sprite.Clip = clip;
			var bitmap = new Bitmap(Root(sprite), 200, 200);
			// A 100 x 100 view of the geometry space onto 200 x 200 doubles it: the 50 x 50 rectangle covers 100 x 100.
			Near(bitmap.At(90, 90), 255, 255, 0, 0, 2, "inside the scaled rectangle");
			Near(bitmap.At(110, 110), 0, 0, 0, 0, 0, "outside it");
		});
	}

	[Fact]
	public void A_geometric_clip_without_a_geometry_does_not_clip()
	{
		Run(() =>
		{
			var sprite = Sprite(0, 0, 20, 20, Red);
			sprite.Clip = _c.CreateGeometricClip();
			Near(new Bitmap(Root(sprite), 20, 20).At(10, 10), 255, 255, 0, 0, 2, "unclipped");
		});
	}

	// ---- redirect --------------------------------------------------------------------------------------------

	[Fact]
	public void A_redirect_visual_draws_its_source_in_its_own_place_and_follows_it()
	{
		Run(() =>
		{
			var source = Sprite(10, 10, 30, 30, Red);
			var redirect = _c.CreateRedirectVisual(source);
			redirect.Offset = new Vector3(60, 40, 0);
			Assert.Same(source, redirect.Source);
			var bitmap = new Bitmap(redirect, 120, 100);
			// The redirect is the root: it is drawn at its offset, with the source at the redirect's origin.
			Near(bitmap.At(65, 45), 255, 255, 0, 0, 2, "the source at the redirect's origin");
			Near(bitmap.At(30, 30), 0, 0, 0, 0, 0, "not where the source is in its own tree");
			((CompositionColorBrush)source.Brush).Color = Green;
			Near(new Bitmap(redirect, 120, 100).At(65, 45), 255, 0, 255, 0, 2, "follows the source");
			source.IsVisible = false;
			Near(new Bitmap(redirect, 120, 100).At(65, 45), 0, 0, 0, 0, 0, "a hidden source draws nothing");
		});
	}

	[Fact]
	public void A_redirect_whose_source_contains_it_draws_without_looping()
	{
		Run(() =>
		{
			var container = _c.CreateContainerVisual();
			container.Size = new Vector2(50, 50);
			container.Children.InsertAtTop(Sprite(0, 0, 10, 10, Red));
			var redirect = _c.CreateRedirectVisual(container);
			container.Children.InsertAtTop(redirect);
			Near(new Bitmap(container, 50, 50).At(5, 5), 255, 255, 0, 0, 2, "the ordinary child");
			var first = _c.CreateRedirectVisual();
			var second = _c.CreateRedirectVisual(first);
			first.Source = second;
			Near(new Bitmap(first, 20, 20).At(5, 5), 0, 0, 0, 0, 0, "a cycle of redirects draws nothing and ends");
		});
	}

	// ---- radial gradient -------------------------------------------------------------------------------------

	CompositionRadialGradientBrush Radial(Color inner, Color outer)
	{
		var brush = _c.CreateRadialGradientBrush();
		brush.ColorStops.Add(_c.CreateColorGradientStop(0, inner));
		brush.ColorStops.Add(_c.CreateColorGradientStop(1, outer));
		return brush;
	}

	[Fact]
	public void A_radial_gradient_runs_from_the_centre_to_the_ellipse()
	{
		Run(() =>
		{
			var brush = Radial(Red, Blue);
			brush.EllipseCenter = new Vector2(50, 50);
			brush.EllipseRadius = new Vector2(50, 50);
			var sprite = Sprite(0, 0, 100, 100);
			sprite.Brush = brush;
			var bitmap = new Bitmap(Root(sprite), 100, 100);
			Near(bitmap.At(50, 50), 255, 255, 0, 0, 6, "centre");
			Near(bitmap.At(75, 50), 255, 128, 0, 127, 8, "halfway");
			Near(bitmap.At(2, 50), 255, 5, 0, 250, 12, "at the edge");
			Near(bitmap.At(3, 3), 255, 0, 0, 255, 2, "outside the ellipse the last stop pads");
		});
	}

	[Fact]
	public void A_relative_radial_gradient_scales_with_the_painted_area_to_an_ellipse()
	{
		Run(() =>
		{
			var brush = Radial(Red, Blue);
			brush.MappingMode = CompositionMappingMode.Relative;
			brush.EllipseCenter = new Vector2(0.5f, 0.5f);
			brush.EllipseRadius = new Vector2(0.5f, 0.5f);
			var sprite = Sprite(0, 0, 200, 100);
			sprite.Brush = brush;
			var bitmap = new Bitmap(Root(sprite), 200, 100);
			Near(bitmap.At(100, 50), 255, 255, 0, 0, 6, "centre");
			Near(bitmap.At(150, 50), 255, 128, 0, 127, 8, "halfway along the long axis");
			Near(bitmap.At(100, 75), 255, 128, 0, 127, 8, "halfway along the short axis");
		});
	}

	[Fact]
	public void The_gradient_origin_offset_moves_the_start_of_the_gradient()
	{
		Run(() =>
		{
			var brush = Radial(Red, Blue);
			brush.EllipseCenter = new Vector2(50, 50);
			brush.EllipseRadius = new Vector2(50, 50);
			brush.GradientOriginOffset = new Vector2(-30, 0);
			var sprite = Sprite(0, 0, 100, 100);
			sprite.Brush = brush;
			var bitmap = new Bitmap(Root(sprite), 100, 100);
			Near(bitmap.At(20, 50), 255, 255, 0, 0, 10, "the origin is pure red");
			Assert.True(bitmap.At(50, 50).R < 220, "the centre is no longer the first stop");
			Assert.True(bitmap.At(90, 50).B > bitmap.At(10, 50).B, "bluer away from the origin");
		});
	}

	[Fact]
	public void A_radial_gradient_of_no_radius_paints_its_last_stop_and_one_without_stops_paints_nothing()
	{
		Run(() =>
		{
			var brush = Radial(Red, Blue);
			var sprite = Sprite(0, 0, 20, 20);
			sprite.Brush = brush;
			Near(new Bitmap(Root(sprite), 20, 20).At(10, 10), 255, 0, 0, 255, 2, "the last stop");
			brush.ColorStops.Clear();
			Near(new Bitmap(Root(sprite), 20, 20).At(10, 10), 0, 0, 0, 0, 0, "no stops");
		});
	}

	// ---- nine grid -------------------------------------------------------------------------------------------

	/// <summary>A 20 x 20 image: red, a green 5 x 5 top left corner and a blue 10 x 10 centre.</summary>
	CompositionSurfaceBrush Image()
	{
		var source = _c.CreateContainerVisual();
		source.Size = new Vector2(20, 20);
		source.Children.InsertAtTop(Sprite(0, 0, 20, 20, Red));
		source.Children.InsertAtTop(Sprite(0, 0, 5, 5, Green));
		source.Children.InsertAtTop(Sprite(5, 5, 10, 10, Blue));
		var surface = _c.CreateVisualSurface();
		surface.SourceVisual = source;
		surface.SourceSize = new Vector2(20, 20);
		return _c.CreateSurfaceBrush(surface);
	}

	[Fact]
	public void A_nine_grid_brush_keeps_the_corners_and_stretches_the_rest()
	{
		Run(() =>
		{
			var grid = _c.CreateNineGridBrush();
			grid.Source = Image();
			grid.SetInsets(5);
			var sprite = Sprite(0, 0, 100, 100);
			sprite.Brush = grid;
			var bitmap = new Bitmap(Root(sprite), 100, 100);
			Near(bitmap.At(2, 2), 255, 0, 255, 0, 6, "the top left corner stays 5 px");
			Near(bitmap.At(40, 2), 255, 255, 0, 0, 6, "the top edge is stretched, red");
			Near(bitmap.At(30, 30), 255, 0, 0, 255, 6, "the centre starts at 5 px and is stretched, blue");
			Near(bitmap.At(50, 50), 255, 0, 0, 255, 6, "the stretched centre");
			Near(bitmap.At(97, 97), 255, 255, 0, 0, 6, "the bottom right corner");
			Near(bitmap.At(97, 50), 255, 255, 0, 0, 6, "the right edge");
		});
	}

	[Fact]
	public void The_inset_scale_grows_the_corners_on_the_destination_and_a_hollow_centre_is_left_out()
	{
		Run(() =>
		{
			var grid = _c.CreateNineGridBrush();
			grid.Source = Image();
			grid.SetInsets(5);
			grid.SetInsetScales(2);
			var sprite = Sprite(0, 0, 100, 100);
			sprite.Brush = grid;
			var bitmap = new Bitmap(Root(sprite), 100, 100);
			Near(bitmap.At(8, 8), 255, 0, 255, 0, 6, "the corner is 10 px");
			Near(bitmap.At(30, 30), 255, 0, 0, 255, 6, "past 10 px is the centre");
			grid.IsCenterHollow = true;
			bitmap = new Bitmap(Root(sprite), 100, 100);
			Near(bitmap.At(50, 50), 0, 0, 0, 0, 0, "hollow centre");
			Near(bitmap.At(50, 3), 255, 255, 0, 0, 6, "the edges are still drawn");
		});
	}

	[Fact]
	public void Corners_that_do_not_fit_shrink_and_a_nine_grid_without_source_paints_nothing()
	{
		Run(() =>
		{
			var grid = _c.CreateNineGridBrush();
			var sprite = Sprite(0, 0, 8, 8);
			sprite.Brush = grid;
			Near(new Bitmap(Root(sprite), 8, 8).At(4, 4), 0, 0, 0, 0, 0, "no source");
			grid.Source = Image();
			grid.SetInsets(5);
			grid.SetInsetScales(4);
			Near(new Bitmap(Root(sprite), 8, 8).At(1, 1), 255, 0, 255, 0, 8, "the corners share the 8 px");
		});
	}

	[Fact]
	public void The_nine_grid_properties_have_the_documented_defaults_and_setters()
	{
		var grid = _c.CreateNineGridBrush();
		Assert.Equal(0f, grid.LeftInset);
		Assert.Equal(1f, grid.TopInsetScale);
		Assert.False(grid.IsCenterHollow);
		grid.SetInsets(1, 2, 3, 4);
		grid.SetInsetScales(5, 6, 7, 8);
		Assert.Equal((1f, 2f, 3f, 4f), (grid.LeftInset, grid.TopInset, grid.RightInset, grid.BottomInset));
		Assert.Equal((5f, 6f, 7f, 8f),
			(grid.LeftInsetScale, grid.TopInsetScale, grid.RightInsetScale, grid.BottomInsetScale));
		var radial = _c.CreateRadialGradientBrush();
		Assert.Equal(Vector2.Zero, radial.EllipseRadius);
		Assert.Equal(Vector2.Zero, radial.GradientOriginOffset);
		var clip = _c.CreateRectangleClip(1, 2, 3, 4);
		Assert.Equal((1f, 2f, 3f, 4f), (clip.Left, clip.Top, clip.Right, clip.Bottom));
		Assert.Equal(Vector2.Zero, clip.TopLeftRadius);
	}
}
