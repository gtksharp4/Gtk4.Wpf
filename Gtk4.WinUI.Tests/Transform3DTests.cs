using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Media3D;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>UIElement.Transform3D: Composite and Perspective transforms, drawn on real widgets and read from pixels.</summary>
public class Transform3DTests : GtkTestBase
{
	const string Ns = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
		+ "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";

	static readonly Color Red = Color.FromArgb(255, 255, 0, 0);

	sealed class Scene : IDisposable
	{
		public Window Window = null!;
		public FrameworkElement Root = null!;

		public void Dispose() => Window.Close();

		public WidgetPixels Until(Func<WidgetPixels, bool> ok, string what)
		{
			WidgetPixels? last = null;
			Assert.True(Pump(() =>
			{
				last = WidgetPixels.Capture(Window.Peer.Widget);
				return ok(last);
			}), what + (last == null ? "" : " (red box " + RedBox(last) + ", 3d " + System.Windows.Media.RendererCapabilities.DrawsThreeD(Window.Peer.Widget) + ")"));
			return last!;
		}
	}

	static Scene Show(FrameworkElement root, double width, double height)
	{
		root.Width = width;
		root.Height = height;
		root.HorizontalAlignment = HorizontalAlignment.Left;
		root.VerticalAlignment = VerticalAlignment.Top;
		var scene = new Scene { Root = root, Window = new Window { NoActivate = true, Content = root } };
		scene.Window.Activate();
		Assert.True(Pump(() => root.Peer.Widget.IsMapped && root.Peer.Widget.Width > 0), "not laid out");
		return scene;
	}

	static bool IsRed(WidgetPixels p, int x, int y) => x >= 0 && y >= 0 && x < p.Width && y < p.Height
		&& p.At(x, y) is var c && c.A > 200 && c.R > 200 && c.G < 60 && c.B < 60;

	/// <summary>
	/// The bounding box of the red pixels that form columns and rows of at least 12 (a stray red pixel group, such as the
	/// window's caption icon, does not count), or an empty box (Right &lt; Left).
	/// </summary>
	static (int Left, int Top, int Right, int Bottom) RedBox(WidgetPixels p)
	{
		var columns = new int[p.Width];
		var rows = new int[p.Height];
		for (int y = 0; y < p.Height; y++)
			for (int x = 0; x < p.Width; x++)
				if (IsRed(p, x, y))
				{
					columns[x]++;
					rows[y]++;
				}
		int left = Array.FindIndex(columns, c => c >= 12), right = Array.FindLastIndex(columns, c => c >= 12);
		int top = Array.FindIndex(rows, c => c >= 12), bottom = Array.FindLastIndex(rows, c => c >= 12);
		return (left, top, right, bottom);
	}

	static int ColumnHeight(WidgetPixels p, int x)
	{
		int count = 0;
		for (int y = 0; y < p.Height; y++)
			if (IsRed(p, x, y))
				count++;
		return count;
	}

	static bool Settled((int Left, int Top, int Right, int Bottom) box, int minWidth, int maxWidth) =>
		box.Right >= box.Left && box.Right - box.Left + 1 is var w && w >= minWidth && w <= maxWidth;

	[Fact]
	public void A_CompositeTransform3D_has_the_documented_defaults()
	{
		var t = new CompositeTransform3D();
		Assert.Equal(0, t.CenterX);
		Assert.Equal(0, t.CenterZ);
		Assert.Equal(0, t.RotationY);
		Assert.Equal(1, t.ScaleX);
		Assert.Equal(1, t.ScaleZ);
		Assert.Equal(0, t.TranslateZ);
		var p = new PerspectiveTransform3D();
		Assert.Equal(0, p.Depth);
		Assert.Equal(0, p.OffsetX);
		Assert.Null(new Border().Transform3D);
		var element = new Border { Transform3D = t };
		Assert.Same(t, element.Transform3D);
		Assert.Same(t, element.GetValue(UIElement.Transform3DProperty));
	}

	[Fact]
	public void A_RotationY_of_60_degrees_narrows_the_element_and_removing_it_restores_the_width()
	{
		Run(() =>
		{
			var element = new Border { Background = new SolidColorBrush(Red) };
			using var scene = Show(element, 200, 100);
			var flat = scene.Until(p => Settled(RedBox(p), 198, 202), "the border was not drawn");
			var origin = RedBox(flat);

			element.Transform3D = new CompositeTransform3D { CenterX = 100, CenterY = 50, RotationY = 60 };
			var turned = scene.Until(p => Settled(RedBox(p), 90, 110), "the rotation did not halve the width");
			var box = RedBox(turned);
			// Parallel projection (no perspective): the rows keep their height and the box stays about its center.
			Assert.InRange(box.Bottom - box.Top + 1, 98, 102);
			Assert.InRange((box.Left + box.Right) / 2, (origin.Left + origin.Right) / 2 - 3, (origin.Left + origin.Right) / 2 + 3);

			element.Transform3D = null!;
			scene.Until(p => Settled(RedBox(p), 198, 202), "removing the transform did not restore the width");
		});
	}

	[Fact]
	public void The_Center_and_Translate_properties_move_the_drawn_element()
	{
		Run(() =>
		{
			var element = new Border { Background = new SolidColorBrush(Red) };
			using var scene = Show(element, 200, 100);
			scene.Until(p => Settled(RedBox(p), 198, 202), "the border was not drawn");
			var origin = RedBox(scene.Until(p => Settled(RedBox(p), 198, 202), "not drawn"));

			var transform = new CompositeTransform3D { TranslateX = 30, TranslateY = 10 };
			element.Transform3D = transform;
			var moved = scene.Until(p => RedBox(p).Left >= origin.Left + 25, "the translation did not move the element");
			var box = RedBox(moved);
			Assert.InRange(box.Left - origin.Left, 28, 32);
			Assert.InRange(box.Top - origin.Top, 8, 12);

			// Scale about the top-left (CenterX/Y 0) keeps the corner and halves the size.
			element.Transform3D = new CompositeTransform3D { ScaleX = 0.5, ScaleY = 0.5 };
			var scaled = scene.Until(p => Settled(RedBox(p), 90, 110), "the scale did not halve the width");
			box = RedBox(scaled);
			Assert.InRange(box.Left - origin.Left, -2, 2);
			Assert.InRange(box.Bottom - box.Top + 1, 48, 52);
		});
	}

	static (int Near, int Far) EdgeHeights(WidgetPixels p)
	{
		var box = RedBox(p);
		int a = ColumnHeight(p, box.Left + 4), b = ColumnHeight(p, box.Right - 4);
		return (Math.Max(a, b), Math.Min(a, b));
	}

	/// <summary>Where the matrix of the element sends a point of its plane (z = 0), after the perspective divide.</summary>
	static (double X, double Y) Project(FrameworkElement element, double x, double y)
	{
		var m = element.Transform3DMatrix!;
		double w = m[3, 0] * x + m[3, 1] * y + m[3, 3];
		return ((m[0, 0] * x + m[0, 1] * y + m[0, 3]) / w, (m[1, 0] * x + m[1, 1] * y + m[1, 3]) / w);
	}

	static Border Panel(double rotationY, double translateZ = 0) => new Border
	{
		Width = 200, Height = 100, Background = new SolidColorBrush(Red), Margin = new Thickness(100, 50, 0, 0),
		HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		Transform3D = new CompositeTransform3D
		{
			CenterX = 100, CenterY = 50, RotationY = rotationY, TranslateZ = translateZ,
		},
	};

	static bool Is3D(Scene scene) =>
		System.Windows.Media.RendererCapabilities.DrawsThreeD(scene.Window.Peer.Widget) == true;

	[Fact]
	public void A_PerspectiveTransform3D_on_an_ancestor_makes_the_near_edge_taller()
	{
		Run(() =>
		{
			var child = Panel(50);
			var root = new Grid { Children = { child } };
			using var scene = Show(root, 400, 200);
			Assert.True(Pump(() => child.Transform3DMatrix != null), "the child has no matrix");

			// Without a perspective the vertical edges keep their height.
			var (_, y0) = Project(child, 0, 0);
			var (_, y1) = Project(child, 0, 100);
			Assert.InRange(y1 - y0, 99.9, 100.1);
			Assert.True(Math.Abs(child.Transform3DMatrix![3, 0]) < 1e-5, "a perspective was applied without an ancestor");

			root.Transform3D = new PerspectiveTransform3D { Depth = 400 };
			Assert.True(Pump(() =>
			{
				var m = child.Transform3DMatrix!;
				return Math.Abs(m[3, 0]) > 1e-4;
			}), "the perspective did not reach the child");
			double Height(double x) => Project(child, x, 100).Y - Project(child, x, 0).Y;
			double left = Height(0), right = Height(200);
			double near = Math.Max(left, right), far = Math.Min(left, right);
			Assert.True(near > 110, $"the near edge ({near}) should be taller than the element (100)");
			Assert.True(far < 90, $"the far edge ({far}) should be shorter than the element (100)");
			// RotationY of +50 about the center turns the right edge (x = 200) away from the viewer.
			Assert.True(left > right, "the right edge should be the far one");

			if (Is3D(scene))
			{
				var pixels = scene.Until(p => { var (n, f) = EdgeHeights(p); return n - f > 15; },
					"the drawing shows no perspective");
				Assert.True(EdgeHeights(pixels).Near > 100);
			}

			root.Transform3D = null!;
			Assert.True(Pump(() => Math.Abs(child.Transform3DMatrix![3, 0]) < 1e-5), "removing the perspective kept the depth");
		});
	}

	[Fact]
	public void The_vanishing_point_is_the_center_of_the_perspective_element_moved_by_its_offset()
	{
		Run(() =>
		{
			// Pushing the plane 100 px toward a viewer 400 px away enlarges it by 400 / (400 - 100) about the vanishing point.
			var child = Panel(0, translateZ: 100);
			var perspective = new PerspectiveTransform3D { Depth = 400 };
			var root = new Grid { Children = { child }, Transform3D = perspective };
			using var scene = Show(root, 400, 200);
			Assert.True(Pump(() => child.Transform3DMatrix != null && Math.Abs(child.Transform3DMatrix[3, 3] - 1) < 1), "no matrix");
			const double Scale = 400.0 / 300;
			// The root is 400 x 200, so its center (200, 100) is (100, 50) in the child's coordinates.
			var (x, y) = Project(child, 0, 0);
			Assert.Equal(100 + (0 - 100) * Scale, x, 2);
			Assert.Equal(50 + (0 - 50) * Scale, y, 2);

			perspective.OffsetX = 40;
			Assert.True(Pump(() => Math.Abs(Project(child, 0, 0).X - (140 + (0 - 140) * Scale)) < 0.01),
				"the offset did not move the vanishing point");
			Assert.Equal(50 + (0 - 50) * Scale, Project(child, 0, 0).Y, 2);
		});
	}

	[Fact]
	public void Changing_the_Depth_redraws_the_descendants()
	{
		Run(() =>
		{
			var child = Panel(50);
			var perspective = new PerspectiveTransform3D { Depth = 2000 };
			var root = new Grid { Children = { child }, Transform3D = perspective };
			using var scene = Show(root, 400, 200);
			Assert.True(Pump(() => Math.Abs(child.Transform3DMatrix?[3, 0] ?? 0) > 1e-5), "no perspective");
			double Ratio() => Math.Abs(Project(child, 0, 100).Y - Project(child, 0, 0).Y)
				/ Math.Abs(Project(child, 200, 100).Y - Project(child, 200, 0).Y);
			double mild = Ratio();
			perspective.Depth = 300;
			Assert.True(Pump(() => Math.Abs(Ratio() - 1) > Math.Abs(mild - 1) * 2), "a smaller Depth did not strengthen the perspective");
		});
	}

	[Fact]
	public void A_Depth_of_zero_gives_no_perspective()
	{
		Run(() =>
		{
			var child = Panel(50);
			var root = new Grid { Children = { child }, Transform3D = new PerspectiveTransform3D() };
			using var scene = Show(root, 400, 200);
			Assert.True(Pump(() => child.Transform3DMatrix != null), "no matrix");
			Assert.True(Math.Abs(child.Transform3DMatrix![3, 0]) < 1e-5);
		});
	}

	[Fact]
	public void Transforms_can_be_written_in_XAML_in_the_default_namespace()
	{
		Run(() =>
		{
			var root = (Grid)XamlReader.Load("<Grid " + Ns + ">"
				+ "<Grid.Transform3D><PerspectiveTransform3D Depth=\"400\" OffsetX=\"5\"/></Grid.Transform3D>"
				+ "<Border x:Name=\"b\" Width=\"200\" Height=\"100\" Background=\"Red\" Margin=\"100,50,0,0\" "
				+ "HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\">"
				+ "<Border.Transform3D><CompositeTransform3D CenterX=\"100\" CenterY=\"50\" RotationY=\"50\"/>"
				+ "</Border.Transform3D></Border></Grid>");
			var perspective = Assert.IsType<PerspectiveTransform3D>(root.Transform3D);
			Assert.Equal(400, perspective.Depth);
			Assert.Equal(5, perspective.OffsetX);
			var child = (Border)root.Children[0];
			var composite = Assert.IsType<CompositeTransform3D>(child.Transform3D);
			Assert.Equal(50, composite.RotationY);
			using var scene = Show(root, 400, 200);
			Assert.True(Pump(() => child.Transform3DMatrix != null && Math.Abs(child.Transform3DMatrix[3, 0]) > 1e-4),
				"the XAML perspective did not reach the child");
			scene.Until(p => Settled(RedBox(p), 100, 150), "the turned element is not drawn");
		});
	}

	[Fact]
	public void A_translated_child_keeps_the_vanishing_point_of_the_perspective_element()
	{
		Run(() =>
		{
			var child = Panel(0, translateZ: 100);
			((CompositeTransform3D)child.Transform3D).TranslateX = 60;
			var root = new Grid { Children = { child }, Transform3D = new PerspectiveTransform3D { Depth = 400 } };
			using var scene = Show(root, 400, 200);
			Assert.True(Pump(() => child.Transform3DMatrix != null && Math.Abs(child.Transform3DMatrix[3, 3] - 1) < 1), "no matrix");
			const double Scale = 400.0 / 300;
			// The vanishing point stays at (100, 50) of the child, whatever the child's own transform moves.
			var (x, y) = Project(child, 0, 0);
			Assert.Equal(100 + (60 - 100) * Scale, x, 2);
			Assert.Equal(50 + (0 - 50) * Scale, y, 2);
			// Layout passes after the transform was drawn must not drift it.
			root.Width = 400;
			root.UpdateLayout();
			Assert.True(Pump(() => scene.Window.Peer.Widget.IsMapped));
			(x, y) = Project(child, 0, 0);
			Assert.Equal(100 + (60 - 100) * Scale, x, 2);
			Assert.Equal(50 + (0 - 50) * Scale, y, 2);
		});
	}

	[Fact]
	public void Nested_3D_transforms_share_the_perspective_of_the_outermost_one()
	{
		Run(() =>
		{
			var inner = new Border
			{
				Width = 100, Height = 50, Background = new SolidColorBrush(Red),
				Transform3D = new CompositeTransform3D { RotationY = 30 },
			};
			var middle = new Border
			{
				Width = 200, Height = 100, Margin = new Thickness(100, 50, 0, 0), Child = inner,
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
				Transform3D = new CompositeTransform3D { RotationY = 30 },
			};
			var root = new Grid { Children = { middle }, Transform3D = new PerspectiveTransform3D { Depth = 400 } };
			using var scene = Show(root, 400, 200);
			Assert.True(Pump(() => middle.Transform3DMatrix != null && inner.Transform3DMatrix != null), "no matrix");
			Assert.True(Math.Abs(middle.Transform3DMatrix![3, 0]) > 1e-4, "the outer element has no perspective");
			Assert.True(Math.Abs(inner.Transform3DMatrix![3, 0]) < 1e-5, "the inner element applied the perspective again");
			// Taking the outer 3D transform away gives the perspective to the inner one.
			middle.Transform3D = null!;
			Assert.True(Pump(() => Math.Abs(inner.Transform3DMatrix![3, 0]) > 1e-4), "the inner element got no perspective");
		});
	}

	[Fact]
	public void The_RenderTransform_keeps_its_RenderTransformOrigin_under_a_Transform3D()
	{
		Run(() =>
		{
			var element = new Border
			{
				Width = 200, Height = 100, Background = new SolidColorBrush(Red),
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
				RenderTransform = new ScaleTransform { ScaleX = 0.5, ScaleY = 0.5 },
				RenderTransformOrigin = new global::Windows.Foundation.Point(0.5, 0.5),
			};
			using var scene = Show(new Grid { Children = { element } }, 400, 200);
			var window = scene.Window.Peer.Widget;
			Gtk.Widget widget = element.Peer.Widget;
			float bx = 0, by = 0, bw = 0, bh = 0;
			bool Scaled(double width)
			{
				if (!widget.IsMapped || !widget.ComputeBounds(window, out var b))
					return false;
				(bx, by, bw, bh) = (b.X, b.Y, b.Width, b.Height);
				return Math.Abs(bw - width) < 2;
			}
			// Scaled about the center: 100 x 50, centered on the 200 x 100 element.
			Assert.True(Pump(() => Scaled(100)), $"the render transform was not applied (width {bw})");
			float centerX = bx + bw / 2, centerY = by + bh / 2;

			element.Transform3D = new CompositeTransform3D { TranslateX = 10 };
			Assert.True(Pump(() => Scaled(100) && Math.Abs(bx + bw / 2 - centerX - 10) < 2),
				$"the render transform lost its origin (bounds {bx}, {by}, {bw} x {bh})");
			Assert.InRange(by + bh / 2 - centerY, -2, 2);
			Assert.InRange(bh, 48, 52);
		});
	}
}
