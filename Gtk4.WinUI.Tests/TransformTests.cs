using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The 2D transforms, the render transform on the element and TransformToVisual.</summary>
public class TransformTests : GtkTestBase
{
	static void Near(Point expected, Point actual)
	{
		Assert.InRange(actual.X, expected.X - 1e-6, expected.X + 1e-6);
		Assert.InRange(actual.Y, expected.Y - 1e-6, expected.Y + 1e-6);
	}

	[Fact]
	public void Matrix_maps_points_with_the_row_vector_convention()
	{
		var m = new Matrix(2, 0, 0, 3, 5, 7);
		Assert.Equal(new Point(25, 37), m.Transform(new Point(10, 10)));
		Assert.False(m.IsIdentity);
		Assert.True(Matrix.Identity.IsIdentity);
		Assert.Equal("Identity", Matrix.Identity.ToString());
		Assert.Equal("2,0,0,3,5,7", m.ToString(System.Globalization.CultureInfo.InvariantCulture));
		Assert.Equal(m, new Matrix(2, 0, 0, 3, 5, 7));
	}

	[Fact]
	public void ScaleTransform_scales_about_its_center()
	{
		Run(() =>
		{
			var t = new ScaleTransform { ScaleX = 2, ScaleY = 3, CenterX = 10, CenterY = 10 };
			Near(new Point(10, 10), t.TransformPoint(new Point(10, 10)));
			Near(new Point(30, 40), t.TransformPoint(new Point(20, 20)));
			Assert.Equal(1.0, new ScaleTransform().ScaleX);
		});
	}

	[Fact]
	public void RotateTransform_rotates_clockwise_in_degrees_about_its_center()
	{
		Run(() =>
		{
			var t = new RotateTransform { Angle = 90, CenterX = 10, CenterY = 10 };
			Near(new Point(10, 20), t.TransformPoint(new Point(20, 10)));
			Near(new Point(0, 0), new RotateTransform { Angle = 360 }.TransformPoint(new Point(0, 0)));
		});
	}

	[Fact]
	public void SkewTransform_shifts_x_by_the_tangent_of_AngleX()
	{
		Run(() =>
		{
			var t = new SkewTransform { AngleX = 45 };
			Near(new Point(15, 10), t.TransformPoint(new Point(5, 10)));
			var about = new SkewTransform { AngleX = 45, CenterY = 10 };
			Near(new Point(5, 10), about.TransformPoint(new Point(5, 10)));
		});
	}

	[Fact]
	public void CompositeTransform_applies_scale_skew_rotate_then_translate()
	{
		Run(() =>
		{
			var t = new CompositeTransform { ScaleX = 2, Rotation = 90, TranslateX = 100, TranslateY = 50 };
			// (1,0) scaled to (2,0), rotated to (0,2), translated.
			Near(new Point(100, 52), t.TransformPoint(new Point(1, 0)));
		});
	}

	[Fact]
	public void TransformGroup_applies_its_children_in_order_and_follows_edits()
	{
		Run(() =>
		{
			var move = new TranslateTransform { X = 10 };
			var group = new TransformGroup();
			group.Children.Add(new ScaleTransform { ScaleX = 2, ScaleY = 2 });
			group.Children.Add(move);
			Near(new Point(12, 2), group.TransformPoint(new Point(1, 1)));
			Assert.Equal(new Matrix(2, 0, 0, 2, 10, 0), group.Value);
			move.X = 20;
			Assert.Equal(20, group.Value.OffsetX);
			group.Children.RemoveAt(1);
			Assert.Equal(new Matrix(2, 0, 0, 2, 0, 0), group.Value);
		});
	}

	[Fact]
	public void MatrixTransform_uses_its_matrix_and_inverts()
	{
		Run(() =>
		{
			var t = new MatrixTransform { Matrix = new Matrix(2, 0, 0, 2, 4, 6) };
			Near(new Point(6, 8), t.TransformPoint(new Point(1, 1)));
			Near(new Point(1, 1), t.Inverse.TransformPoint(new Point(6, 8)));
			Assert.Null(new MatrixTransform { Matrix = new Matrix(0, 0, 0, 0, 0, 0) }.Inverse);
		});
	}

	[Fact]
	public void TryTransform_reports_success_and_TransformBounds_encloses_the_rotated_rectangle()
	{
		Run(() =>
		{
			var t = new RotateTransform { Angle = 90 };
			Assert.True(t.TryTransform(new Point(1, 0), out var p));
			Near(new Point(0, 1), p);
			var b = t.TransformBounds(new Rect(0, 0, 10, 20));
			Assert.InRange(b.X, -20 - 1e-6, -20 + 1e-6);
			Assert.InRange(b.Width, 20 - 1e-6, 20 + 1e-6);
			Assert.InRange(b.Height, 10 - 1e-6, 10 + 1e-6);
		});
	}

	[Fact]
	public void The_render_transform_reaches_the_peer_and_follows_later_property_changes()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			Assert.Null(rect.RenderTransform);
			var move = new TranslateTransform { X = 4, Y = 5 };
			rect.RenderTransform = move;
			Assert.Equal(4, rect.Peer.RenderTransform!.Value.OffsetX);
			move.X = 9;
			Assert.Equal(9, rect.Peer.RenderTransform!.Value.OffsetX);
			rect.RenderTransform = new ScaleTransform { ScaleX = 3 };
			Assert.Equal(3, rect.Peer.RenderTransform!.Value.M11);
			rect.RenderTransform = null!;
			Assert.True(rect.Peer.RenderTransform == null || rect.Peer.RenderTransform!.Value.IsIdentity);
		});
	}

	[Fact]
	public void A_group_edit_after_it_became_the_render_transform_reaches_the_peer()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			var group = new TransformGroup();
			rect.RenderTransform = group;
			Assert.True(rect.Peer.RenderTransform!.Value.IsIdentity);
			group.Children.Add(new TranslateTransform { X = 7 });
			Assert.Equal(7, rect.Peer.RenderTransform!.Value.OffsetX);
		});
	}

	[Fact]
	public void RenderTransformOrigin_is_still_mirrored_beside_the_transform()
	{
		Run(() =>
		{
			var rect = new Rectangle { RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform { Angle = 10 } };
			Assert.Equal(0.5, rect.Peer.RenderTransformOrigin.X);
			Assert.Equal(10, ((RotateTransform)rect.RenderTransform).Angle);
		});
	}

	[Fact]
	public void TransformToVisual_gives_layout_offsets_and_includes_the_render_transform()
	{
		Run(() =>
		{
			var rect = new Rectangle { Width = 50, Height = 40 };
			Canvas.SetLeft(rect, 30);
			Canvas.SetTop(rect, 20);
			var canvas = new Canvas { Width = 300, Height = 200 };
			canvas.Children.Add(rect);
			var window = new Window { NoActivate = true, Content = canvas };
			window.Activate();
			Assert.True(Pump(() => rect.Peer.ActualWidth > 0 && rect.Peer.Widget.IsMapped), "not laid out");
			Near(new Point(30, 20), rect.TransformToVisual(canvas).TransformPoint(new Point(0, 0)));
			Near(new Point(40, 30), rect.TransformToVisual(canvas).TransformPoint(new Point(10, 10)));
			Near(new Point(-30, -20), canvas.TransformToVisual(rect).TransformPoint(new Point(0, 0)));

			rect.RenderTransform = new TranslateTransform { X = 5, Y = 7 };
			Pump(() => false, 400);
			Near(new Point(35, 27), rect.TransformToVisual(canvas).TransformPoint(new Point(0, 0)));
			Near(new Point(35, 27), rect.TransformToVisual(canvas).TransformPoint(new Point(0, 0)));
			// A scale about the center keeps the center and doubles distances from it.
			rect.RenderTransformOrigin = new Point(0.5, 0.5);
			rect.RenderTransform = new ScaleTransform { ScaleX = 2, ScaleY = 2 };
			Pump(() => false, 400);
			Near(new Point(5, 0), rect.TransformToVisual(canvas).TransformPoint(new Point(0, 0)));
			// After GTK has applied the CSS transform the layout offset must not pick it up a second time.
			Pump(() => false, 500);
			Near(new Point(5, 0), rect.TransformToVisual(canvas).TransformPoint(new Point(0, 0)));
			window.Close();
		});
	}

	[Fact]
	public void TransformToVisual_between_unrelated_trees_throws()
	{
		Run(() =>
		{
			var a = new Canvas();
			var b = new Canvas();
			Assert.Throws<ArgumentException>(() => a.TransformToVisual(b));
		});
	}
}
