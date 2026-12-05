using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>Composition visuals drawn over an element of a real window, read back from the rendered pixels.</summary>
public class CompositionRenderingTests : GtkTestBase
{
	static readonly Color Red = Color.FromArgb(255, 255, 0, 0);
	static readonly Color Blue = Color.FromArgb(255, 0, 0, 255);

	sealed class Scene : IDisposable
	{
		public Window Window = null!;
		public Border Element = null!;
		public Compositor Compositor = null!;

		public void Dispose() => Window.Close();
	}

	/// <summary>A 200 x 120 border at the top left of a window, with a compositor to draw over it.</summary>
	Scene Show()
	{
		var scene = new Scene();
		scene.Element = new Border
		{
			Width = 200, Height = 120, HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
		};
		scene.Window = new Window { NoActivate = true, Content = scene.Element };
		scene.Window.Activate();
		scene.Compositor = scene.Window.Compositor;
		Assert.True(Pump(() => scene.Element.Peer.Widget.IsMapped && scene.Element.Peer.Widget.Width > 0), "not laid out");
		return scene;
	}

	/// <summary>The pixels of the window and the position of the element in them.</summary>
	static (WidgetPixels Pixels, int X, int Y) Snap(Scene scene)
	{
		Pump(() => false, 400);
		var pixels = WidgetPixels.Capture(scene.Window.Peer.Widget);
		Assert.True(scene.Element.Peer.Widget.ComputeBounds(scene.Window.Peer.Widget, out var bounds), "no bounds");
		return (pixels, (int)Math.Round(bounds.X), (int)Math.Round(bounds.Y));
	}

	static void AssertColor(Color expected, (byte A, byte R, byte G, byte B) actual, string what, int tolerance = 8)
	{
		Assert.True(Math.Abs(expected.R - actual.R) <= tolerance && Math.Abs(expected.G - actual.G) <= tolerance
			&& Math.Abs(expected.B - actual.B) <= tolerance,
			$"{what}: expected ({expected.R},{expected.G},{expected.B}) but was ({actual.R},{actual.G},{actual.B})");
	}

	static bool IsBackground((byte A, byte R, byte G, byte B) c) => c.R > 200 && c.G > 200 && c.B > 200
		|| c.R < 60 && c.G < 60 && c.B < 60;

	[Fact]
	public void A_sprite_visual_with_a_colour_brush_is_painted_over_the_element_at_its_offset_and_size()
	{
		Run(() =>
		{
			using var scene = Show();
			var sprite = scene.Compositor.CreateSpriteVisual();
			sprite.Brush = scene.Compositor.CreateColorBrush(Red);
			sprite.Size = new Vector2(60, 40);
			sprite.Offset = new Vector3(20, 10, 0);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);
			Assert.Same(sprite, ElementCompositionPreview.GetElementChildVisual(scene.Element));
			var (pixels, x, y) = Snap(scene);
			AssertColor(Red, pixels.At(x + 50, y + 30), "inside");
			Assert.True(IsBackground(pixels.At(x + 10, y + 30)), "left of the sprite");
			Assert.True(IsBackground(pixels.At(x + 100, y + 30)), "right of the sprite");
			Assert.True(IsBackground(pixels.At(x + 50, y + 70)), "below the sprite");
		});
	}

	[Fact]
	public void The_child_visual_follows_property_changes_and_a_manual_clock_animation_of_its_offset()
	{
		Run(() =>
		{
			AnimationClock.Manual = true;
			try
			{
				using var scene = Show();
				var sprite = scene.Compositor.CreateSpriteVisual();
				sprite.Brush = scene.Compositor.CreateColorBrush(Red);
				sprite.Size = new Vector2(40, 40);
				ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);
				var move = scene.Compositor.CreateVector3KeyFrameAnimation();
				move.InsertKeyFrame(1f, new Vector3(100, 0, 0));
				move.Duration = TimeSpan.FromSeconds(1);
				sprite.StartAnimation("Offset", move);

				var (start, x, y) = Snap(scene);
				AssertColor(Red, start.At(x + 20, y + 20), "at the start");
				Assert.True(IsBackground(start.At(x + 120, y + 20)), "the target before the move");

				AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
				var (half, _, _) = Snap(scene);
				AssertColor(Red, half.At(x + 70, y + 20), "half way");
				Assert.True(IsBackground(half.At(x + 20, y + 20)), "the start after half the move");

				AnimationClock.Advance(TimeSpan.FromMilliseconds(600));
				var (end, _, _) = Snap(scene);
				AssertColor(Red, end.At(x + 120, y + 20), "at the end");
				Assert.True(IsBackground(end.At(x + 20, y + 20)), "the start at the end");
			}
			finally
			{
				AnimationClock.Manual = false;
			}
		});
	}

	[Fact]
	public void Opacity_blends_the_visual_and_nested_visuals_transform_with_their_parent()
	{
		Run(() =>
		{
			using var scene = Show();
			var root = scene.Compositor.CreateContainerVisual();
			var half = scene.Compositor.CreateSpriteVisual();
			half.Brush = scene.Compositor.CreateColorBrush(Color.FromArgb(255, 0, 0, 0));
			half.Size = new Vector2(40, 40);
			half.Opacity = 0.5f;
			root.Children.InsertAtTop(half);
			var group = scene.Compositor.CreateContainerVisual();
			group.Offset = new Vector3(100, 20, 0);
			var child = scene.Compositor.CreateSpriteVisual();
			child.Brush = scene.Compositor.CreateColorBrush(Blue);
			child.Offset = new Vector3(10, 10, 0);
			child.Size = new Vector2(30, 30);
			group.Children.InsertAtTop(child);
			root.Children.InsertAtTop(group);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, root);

			var (pixels, x, y) = Snap(scene);
			var blended = pixels.At(x + 20, y + 20);
			Assert.InRange(blended.R, 90, 170);
			AssertColor(Blue, pixels.At(x + 125, y + 45), "the nested child at the parent offset plus its own");
			Assert.True(IsBackground(pixels.At(x + 110, y + 25)), "outside the nested child");
		});
	}

	[Fact]
	public void Scale_and_rotation_about_the_centre_point_and_the_anchor_point_place_the_visual()
	{
		Run(() =>
		{
			using var scene = Show();
			var root = scene.Compositor.CreateContainerVisual();
			var scaled = scene.Compositor.CreateSpriteVisual();
			scaled.Brush = scene.Compositor.CreateColorBrush(Red);
			scaled.Size = new Vector2(20, 20);
			scaled.Offset = new Vector3(40, 40, 0);
			scaled.CenterPoint = new Vector3(10, 10, 0);
			scaled.Scale = new Vector3(3, 1, 1);
			root.Children.InsertAtTop(scaled);
			var anchored = scene.Compositor.CreateSpriteVisual();
			anchored.Brush = scene.Compositor.CreateColorBrush(Blue);
			anchored.Size = new Vector2(20, 20);
			anchored.AnchorPoint = new Vector2(1, 1);
			anchored.Offset = new Vector3(190, 110, 0);
			root.Children.InsertAtTop(anchored);
			var turned = scene.Compositor.CreateSpriteVisual();
			turned.Brush = scene.Compositor.CreateColorBrush(Red);
			turned.Size = new Vector2(40, 10);
			turned.Offset = new Vector3(120, 50, 0);
			turned.CenterPoint = new Vector3(20, 5, 0);
			turned.RotationAngleInDegrees = 90;
			root.Children.InsertAtTop(turned);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, root);

			var (pixels, x, y) = Snap(scene);
			AssertColor(Red, pixels.At(x + 30, y + 50), "scaled wider to the left");
			AssertColor(Red, pixels.At(x + 70, y + 50), "scaled wider to the right");
			Assert.True(IsBackground(pixels.At(x + 30, y + 35)), "scaled does not grow vertically");
			AssertColor(Blue, pixels.At(x + 180, y + 100), "the anchored visual ends at its offset");
			Assert.True(IsBackground(pixels.At(x + 195, y + 115)), "past the offset");
			// Turned a quarter about its centre: the 40 x 10 bar stands up around (140, 55).
			AssertColor(Red, pixels.At(x + 140, y + 38), "the rotated bar is tall");
			Assert.True(IsBackground(pixels.At(x + 125, y + 55)), "the rotated bar is no longer wide");
		});
	}

	[Fact]
	public void An_inset_clip_and_the_visibility_of_a_visual_limit_what_is_painted()
	{
		Run(() =>
		{
			using var scene = Show();
			var root = scene.Compositor.CreateContainerVisual();
			var clipped = scene.Compositor.CreateSpriteVisual();
			clipped.Brush = scene.Compositor.CreateColorBrush(Red);
			clipped.Size = new Vector2(80, 40);
			clipped.Clip = scene.Compositor.CreateInsetClip(20, 10, 20, 10);
			root.Children.InsertAtTop(clipped);
			var hidden = scene.Compositor.CreateSpriteVisual();
			hidden.Brush = scene.Compositor.CreateColorBrush(Blue);
			hidden.Size = new Vector2(40, 40);
			hidden.Offset = new Vector3(120, 0, 0);
			hidden.IsVisible = false;
			root.Children.InsertAtTop(hidden);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, root);

			var (pixels, x, y) = Snap(scene);
			AssertColor(Red, pixels.At(x + 40, y + 20), "inside the clip");
			Assert.True(IsBackground(pixels.At(x + 10, y + 20)), "left of the clip");
			Assert.True(IsBackground(pixels.At(x + 40, y + 5)), "above the clip");
			Assert.True(IsBackground(pixels.At(x + 140, y + 20)), "an invisible visual");

			hidden.IsVisible = true;
			var (shown, _, _) = Snap(scene);
			AssertColor(Blue, shown.At(x + 140, y + 20), "visible again");
		});
	}

	[Fact]
	public void A_linear_gradient_brush_runs_between_its_stops_and_relative_mapping_follows_the_size()
	{
		Run(() =>
		{
			using var scene = Show();
			var gradient = scene.Compositor.CreateLinearGradientBrush();
			gradient.MappingMode = CompositionMappingMode.Relative;
			gradient.StartPoint = new Vector2(0, 0);
			gradient.EndPoint = new Vector2(1, 0);
			gradient.ColorStops.Add(scene.Compositor.CreateColorGradientStop(0f, Color.FromArgb(255, 0, 0, 0)));
			gradient.ColorStops.Add(scene.Compositor.CreateColorGradientStop(1f, Color.FromArgb(255, 255, 255, 255)));
			var sprite = scene.Compositor.CreateSpriteVisual();
			sprite.Brush = gradient;
			sprite.Size = new Vector2(200, 50);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);

			var (pixels, x, y) = Snap(scene);
			var left = pixels.At(x + 10, y + 25);
			var middle = pixels.At(x + 100, y + 25);
			var right = pixels.At(x + 190, y + 25);
			Assert.True(left.R < 40, "dark at the start: " + left.R);
			Assert.InRange(middle.R, 100, 156);
			Assert.True(right.R > 215, "light at the end: " + right.R);
		});
	}

	[Fact]
	public void Shapes_are_filled_and_stroked_with_their_geometry_transforms_and_dashes()
	{
		Run(() =>
		{
			using var scene = Show();
			var c = scene.Compositor;
			var shapes = c.CreateShapeVisual();
			shapes.Size = new Vector2(200, 120);

			var rectangle = c.CreateRectangleGeometry();
			rectangle.Size = new Vector2(40, 30);
			var filled = c.CreateSpriteShape(rectangle);
			filled.FillBrush = c.CreateColorBrush(Red);
			filled.Offset = new Vector2(10, 10);
			shapes.Shapes.Add(filled);

			var ellipse = c.CreateEllipseGeometry();
			ellipse.Radius = new Vector2(20, 10);
			var disc = c.CreateSpriteShape(ellipse);
			disc.FillBrush = c.CreateColorBrush(Blue);
			disc.Offset = new Vector2(100, 30);
			shapes.Shapes.Add(disc);

			var rounded = c.CreateRoundedRectangleGeometry();
			rounded.Size = new Vector2(40, 40);
			rounded.CornerRadius = new Vector2(20, 20);
			var pill = c.CreateSpriteShape(rounded);
			pill.FillBrush = c.CreateColorBrush(Red);
			pill.Offset = new Vector2(140, 60);
			shapes.Shapes.Add(pill);

			var outline = c.CreateRectangleGeometry();
			outline.Size = new Vector2(60, 20);
			var frame = c.CreateSpriteShape(outline);
			frame.StrokeBrush = c.CreateColorBrush(Blue);
			frame.StrokeThickness = 6;
			frame.Offset = new Vector2(20, 70);
			shapes.Shapes.Add(frame);

			var group = c.CreateContainerShape();
			group.Offset = new Vector2(100, 90);
			var inner = c.CreateSpriteShape(c.CreateRectangleGeometry());
			((CompositionRectangleGeometry)inner.Geometry).Size = new Vector2(20, 20);
			inner.FillBrush = c.CreateColorBrush(Red);
			group.Shapes.Add(inner);
			group.Scale = new Vector2(2, 1);
			shapes.Shapes.Add(group);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, shapes);

			var (pixels, x, y) = Snap(scene);
			AssertColor(Red, pixels.At(x + 30, y + 25), "rectangle fill at its offset");
			Assert.True(IsBackground(pixels.At(x + 5, y + 25)), "outside the rectangle");
			AssertColor(Blue, pixels.At(x + 100, y + 30), "ellipse centre");
			AssertColor(Blue, pixels.At(x + 118, y + 30), "ellipse near the horizontal radius");
			Assert.True(IsBackground(pixels.At(x + 100, y + 45)), "outside the vertical radius");
			AssertColor(Red, pixels.At(x + 160, y + 80), "rounded rectangle centre");
			Assert.True(IsBackground(pixels.At(x + 141, y + 61)), "rounded corner is cut");
			AssertColor(Blue, pixels.At(x + 50, y + 70), "stroke on the edge");
			Assert.True(IsBackground(pixels.At(x + 50, y + 80)), "an outline has no fill");
			AssertColor(Red, pixels.At(x + 135, y + 100), "group scale doubles the width");
		});
	}

	[Fact]
	public void A_dashed_stroke_leaves_gaps_and_a_path_geometry_from_the_layers_geometry_is_drawn()
	{
		Run(() =>
		{
			using var scene = Show();
			var c = scene.Compositor;
			var shapes = c.CreateShapeVisual();
			shapes.Size = new Vector2(200, 120);

			var line = c.CreateLineGeometry();
			line.Start = new Vector2(10, 20);
			line.End = new Vector2(190, 20);
			var dashed = c.CreateSpriteShape(line);
			dashed.StrokeBrush = c.CreateColorBrush(Red);
			dashed.StrokeThickness = 10;
			dashed.StrokeDashArray.Add(2f);
			dashed.StrokeDashArray.Add(2f);
			shapes.Shapes.Add(dashed);

			var geometry = new Microsoft.UI.Xaml.Media.PathGeometry { Data = "M 0,0 L 40,0 L 40,40 L 0,40 Z" };
			var path = c.CreateSpriteShape(c.CreatePathGeometry(CompositionPath.FromGeometry(geometry)));
			path.FillBrush = c.CreateColorBrush(Blue);
			path.Offset = new Vector2(80, 50);
			shapes.Shapes.Add(path);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, shapes);

			var (pixels, x, y) = Snap(scene);
			// Dashes of 20 on, 20 off, from x = 10.
			AssertColor(Red, pixels.At(x + 20, y + 20), "first dash");
			Assert.True(IsBackground(pixels.At(x + 40, y + 20)), "first gap");
			AssertColor(Red, pixels.At(x + 60, y + 20), "second dash");
			AssertColor(Blue, pixels.At(x + 100, y + 70), "the path is filled");
			Assert.True(IsBackground(pixels.At(x + 70, y + 70)), "outside the path");
		});
	}

	[Fact]
	public void Replacing_the_child_visual_removes_the_old_one_and_a_null_visual_clears_the_element()
	{
		Run(() =>
		{
			using var scene = Show();
			var first = scene.Compositor.CreateSpriteVisual();
			first.Brush = scene.Compositor.CreateColorBrush(Red);
			first.Size = new Vector2(50, 50);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, first);
			var (pixels, x, y) = Snap(scene);
			AssertColor(Red, pixels.At(x + 25, y + 25), "first");

			var second = scene.Compositor.CreateSpriteVisual();
			second.Brush = scene.Compositor.CreateColorBrush(Blue);
			second.Size = new Vector2(50, 50);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, second);
			(pixels, _, _) = Snap(scene);
			AssertColor(Blue, pixels.At(x + 25, y + 25), "second");

			ElementCompositionPreview.SetElementChildVisual(scene.Element, null!);
			(pixels, _, _) = Snap(scene);
			Assert.True(IsBackground(pixels.At(x + 25, y + 25)), "cleared");
			Assert.Null(ElementCompositionPreview.GetElementChildVisual(scene.Element));
		});
	}

	[Fact]
	public void RelativeSizeAdjustment_sizes_the_visual_from_the_element_it_covers()
	{
		Run(() =>
		{
			using var scene = Show();
			var sprite = scene.Compositor.CreateSpriteVisual();
			sprite.Brush = scene.Compositor.CreateColorBrush(Blue);
			sprite.RelativeSizeAdjustment = new Vector2(0.5f, 1f);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, sprite);
			var (pixels, x, y) = Snap(scene);
			AssertColor(Blue, pixels.At(x + 50, y + 100), "inside the left half");
			Assert.True(IsBackground(pixels.At(x + 150, y + 60)), "right half stays empty");
		});
	}

	[Fact]
	public void The_element_visual_fades_and_moves_the_element_it_belongs_to()
	{
		Run(() =>
		{
			using var scene = Show();
			var visual = ElementCompositionPreview.GetElementVisual(scene.Element);
			Assert.Same(visual, ElementCompositionPreview.GetElementVisual(scene.Element));
			Assert.Equal(200f, visual.Size.X);
			Assert.Equal(120f, visual.Size.Y);
			visual.Opacity = 0.25f;
			Assert.Equal(0.25, scene.Element.Peer.Opacity, 3);
			visual.Offset = new Vector3(30, 5, 0);
			var transform = scene.Element.Peer.RenderTransform!.Value;
			Assert.Equal(30, transform.OffsetX, 3);
			Assert.Equal(5, transform.OffsetY, 3);
			visual.Scale = new Vector3(2, 2, 1);
			visual.CenterPoint = new Vector3(100, 60, 0);
			transform = scene.Element.Peer.RenderTransform!.Value;
			Assert.Equal(2, transform.M11, 3);
			Assert.Equal(-70, transform.OffsetX, 3);
			visual.Offset = Vector3.Zero;
			visual.Scale = Vector3.One;
			Assert.True(scene.Element.Peer.RenderTransform == null || scene.Element.Peer.RenderTransform!.Value.IsIdentity);
		});
	}

	[Fact]
	public void Translation_and_StartAnimation_of_the_element_animate_through_its_visual()
	{
		Run(() =>
		{
			AnimationClock.Manual = true;
			try
			{
				using var scene = Show();
				scene.Element.Translation = new Vector3(0, 8, 0);
				Assert.Equal(new Vector3(0, 8, 0), scene.Element.Translation);
				Assert.Equal(8, scene.Element.Peer.RenderTransform!.Value.OffsetY, 3);

				var slide = scene.Compositor.CreateVector3KeyFrameAnimation();
				slide.Target = "Translation";
				slide.InsertKeyFrame(1f, new Vector3(40, 8, 0));
				slide.Duration = TimeSpan.FromSeconds(1);
				scene.Element.StartAnimation(slide);
				AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
				Assert.Equal(20, scene.Element.Translation.X, 3);
				Assert.Equal(20, scene.Element.Peer.RenderTransform!.Value.OffsetX, 3);
				scene.Element.StopAnimation(slide);
				AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
				Assert.Equal(20, scene.Element.Translation.X, 3);
			}
			finally
			{
				AnimationClock.Manual = false;
			}
		});
	}

	[Fact]
	public void The_window_compositor_is_shared_and_ListViewBase_connected_animations_complete_as_no_ops()
	{
		Run(() =>
		{
			using var scene = Show();
			Assert.NotNull(scene.Window.Compositor);
			Assert.Same(scene.Window.Compositor, new Window().Compositor);

			var list = new ListView();
			var animation = list.PrepareConnectedAnimation("key", new object(), "name");
			Assert.NotNull(animation);
			int completed = 0;
			animation.Completed += (s, e) => completed++;
			var started = list.TryStartConnectedAnimationAsync(animation, new object(), "name");
			Assert.True(Pump(() => started.Status != global::Windows.Foundation.AsyncStatus.Started));
			Assert.True(started.GetResults());
			Assert.True(Pump(() => completed == 1));
			Assert.False(list.TryStartConnectedAnimationAsync(animation, new object(), "name").GetResults());
		});
	}

	sealed class UserGeometrySource : global::Windows.Graphics.IGeometrySource2D
	{
	}

	[Fact]
	public void A_path_over_a_geometry_source_of_the_app_draws_nothing_and_does_not_throw()
	{
		Run(() =>
		{
			using var scene = Show();
			var c = scene.Compositor;
			var shapes = c.CreateShapeVisual();
			shapes.Size = new Vector2(200, 120);
			var path = c.CreateSpriteShape(c.CreatePathGeometry(new CompositionPath(new UserGeometrySource())));
			path.FillBrush = c.CreateColorBrush(Red);
			path.StrokeBrush = c.CreateColorBrush(Red);
			path.StrokeThickness = 6;
			shapes.Shapes.Add(path);
			ElementCompositionPreview.SetElementChildVisual(scene.Element, shapes);

			var (pixels, x, y) = Snap(scene);
			Assert.True(IsBackground(pixels.At(x + 100, y + 60)), "nothing is drawn for a source the layer cannot read");
		});
	}

	[Fact]
	public void The_Rotation_target_of_an_element_animation_drives_the_rotation_in_degrees()
	{
		Run(() =>
		{
			AnimationClock.Manual = true;
			try
			{
				using var scene = Show();
				var turn = scene.Compositor.CreateScalarKeyFrameAnimation();
				turn.Target = "Rotation";
				turn.InsertKeyFrame(1f, 90f);
				turn.Duration = TimeSpan.FromSeconds(1);
				scene.Element.StartAnimation(turn);
				AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
				var visual = ElementCompositionPreview.GetElementVisual(scene.Element);
				Assert.Equal(45f, visual.RotationAngleInDegrees, 2);
				var transform = scene.Element.Peer.RenderTransform!.Value;
				Assert.Equal(Math.Cos(Math.PI / 4), transform.M11, 3);
				scene.Element.StopAnimation(turn);
			}
			finally
			{
				AnimationClock.Manual = false;
			}
		});
	}

	[Fact]
	public void The_element_visual_keeps_the_origin_of_the_element_and_follows_its_size()
	{
		Run(() =>
		{
			using var scene = Show();
			scene.Element.RenderTransformOrigin = new global::Windows.Foundation.Point(0.5, 0.5);
			var visual = ElementCompositionPreview.GetElementVisual(scene.Element);
			visual.Offset = new Vector3(10, 0, 0);
			Assert.Equal(0, scene.Element.Peer.RenderTransformOrigin.X);
			scene.Element.RenderTransform = new Microsoft.UI.Xaml.Media.RotateTransform { Angle = 30 };
			Assert.Equal(0.5, scene.Element.Peer.RenderTransformOrigin.X);
			Assert.Equal(0.5, scene.Element.Peer.RenderTransformOrigin.Y);
			scene.Element.RenderTransform = null!;
			Assert.Equal(0, scene.Element.Peer.RenderTransformOrigin.X);
			visual.Offset = Vector3.Zero;
			Assert.Equal(0.5, scene.Element.Peer.RenderTransformOrigin.X);

			scene.Element.Width = 260;
			Assert.True(Pump(() => visual.Size.X == 260), "the visual size did not follow the element");
		});
	}
}
