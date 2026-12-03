using System;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Xunit;
using WpfC = System.Windows.Controls;
using WpfM = System.Windows.Media;
using WpfS = System.Windows.Shapes;

namespace Gtk4.WinUI.Tests;

public class BrushAndShapeTests : GtkTestBase
{
	[Fact]
	public void A_SolidColorBrush_is_shared_with_the_peer_whose_state_follows_later_edits()
	{
		Run(() =>
		{
			var brush = new SolidColorBrush(Colors.Red);
			var first = new TextBlock { Foreground = brush };
			var second = new TextBlock { Foreground = brush };
			var peer = (WpfM.SolidColorBrush)((WpfC.TextBlock)first.Peer).Foreground;
			Assert.Same(peer, ((WpfC.TextBlock)second.Peer).Foreground);
			Assert.Equal(WpfM.Color.FromArgb(255, 255, 0, 0), peer.Color);
			brush.Color = Colors.Blue;
			brush.Opacity = 0.5;
			Assert.Equal(WpfM.Color.FromArgb(255, 0, 0, 255), peer.Color);
			Assert.Equal(0.5, peer.Opacity);
		});
	}

	[Fact]
	public void A_LinearGradientBrush_maps_stops_points_spread_and_follows_later_edits()
	{
		Run(() =>
		{
			var brush = new LinearGradientBrush
			{
				StartPoint = new Point(0, 0.25),
				EndPoint = new Point(1, 0.75),
				SpreadMethod = GradientSpreadMethod.Reflect,
				MappingMode = BrushMappingMode.Absolute,
			};
			brush.GradientStops.Add(new GradientStop { Color = Colors.Red, Offset = 0 });
			var stop = new GradientStop { Color = Colors.Lime, Offset = 1 };
			brush.GradientStops.Add(stop);
			var rect = new Rectangle { Fill = brush };
			var peer = (WpfM.LinearGradientBrush)((WpfS.Rectangle)rect.Peer).Fill!;
			Assert.Equal(new System.Windows.Point(0, 0.25), peer.StartPoint);
			Assert.Equal(new System.Windows.Point(1, 0.75), peer.EndPoint);
			Assert.Equal(WpfM.GradientSpreadMethod.Reflect, peer.SpreadMethod);
			Assert.Equal(WpfM.BrushMappingMode.Absolute, peer.MappingMode);
			Assert.Equal(2, peer.GradientStops.Count);
			Assert.Equal(1.0, peer.GradientStops[1].Offset);
			stop.Color = Colors.Blue;
			Assert.Equal(WpfM.Color.FromArgb(255, 0, 0, 255), peer.GradientStops[1].Color);
			brush.GradientStops.RemoveAt(0);
			Assert.Single(peer.GradientStops);
		});
	}

	[Fact]
	public void The_angle_constructor_puts_the_gradient_line_through_the_centre()
	{
		var stops = new GradientStopCollection { new GradientStop { Offset = 0 }, new GradientStop { Offset = 1 } };
		var horizontal = new LinearGradientBrush(stops, 0);
		Assert.Equal(new Point(0, 0.5), horizontal.StartPoint);
		Assert.Equal(new Point(1, 0.5), horizontal.EndPoint);
		var vertical = new LinearGradientBrush(stops, 90);
		Assert.Equal(0.5, vertical.StartPoint.X, 6);
		Assert.Equal(0.0, vertical.StartPoint.Y, 6);
		Assert.Equal(1.0, vertical.EndPoint.Y, 6);
		Assert.Equal(new Point(1, 1), new LinearGradientBrush().EndPoint);
	}

	[Fact]
	public void A_RadialGradientBrush_exposes_an_observable_stop_vector_and_maps_to_the_peer()
	{
		Run(() =>
		{
			var brush = new RadialGradientBrush { Center = new Point(0.4, 0.6), RadiusX = 0.3, RadiusY = 0.2 };
			int changes = 0;
			brush.GradientStops.VectorChanged += (s, e) => changes++;
			brush.GradientStops.Add(new GradientStop { Color = Colors.White, Offset = 0 });
			brush.GradientStops.Add(new GradientStop { Color = Colors.Black, Offset = 1 });
			Assert.True(changes >= 2);
			var peer = (WpfM.RadialGradientBrush)brush.ToWpfBrush()!;
			Assert.Equal(new System.Windows.Point(0.4, 0.6), peer.Center);
			Assert.Equal(0.3, peer.RadiusX);
			Assert.Equal(0.2, peer.RadiusY);
			Assert.Equal(2, peer.GradientStops.Count);
			brush.RadiusX = 0.9;
			Assert.Equal(0.9, peer.RadiusX);
		});
	}

	[Fact]
	public void AcrylicBrush_is_a_flat_tint_or_the_fallback_colour()
	{
		Run(() =>
		{
			var acrylic = new AcrylicBrush { TintColor = Windows.UI.Color.FromArgb(255, 10, 20, 30), TintOpacity = 0.5 };
			var peer = (WpfM.SolidColorBrush)acrylic.ToWpfBrush()!;
			Assert.Equal(WpfM.Color.FromArgb(128, 10, 20, 30), peer.Color);
			acrylic.FallbackColor = Windows.UI.Color.FromArgb(255, 1, 2, 3);
			acrylic.AlwaysUseFallback = true;
			Assert.Equal(WpfM.Color.FromArgb(255, 1, 2, 3), peer.Color);
		});
	}

	[Fact]
	public void Rectangle_and_Ellipse_use_the_matching_peers_and_the_stroke_properties()
	{
		Run(() =>
		{
			var rect = new Rectangle
			{
				RadiusX = 4, RadiusY = 5, Fill = new SolidColorBrush(Colors.Red), Stroke = new SolidColorBrush(Colors.Blue),
				StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round, StrokeMiterLimit = 7,
				StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Square,
				StrokeDashCap = PenLineCap.Triangle, StrokeDashOffset = 2, Stretch = Stretch.UniformToFill,
			};
			var peer = (WpfS.Rectangle)rect.Peer;
			Assert.Equal(4, peer.RadiusX);
			Assert.Equal(5, peer.RadiusY);
			Assert.Equal(3, peer.StrokeThickness);
			Assert.Equal(WpfM.PenLineJoin.Round, peer.StrokeLineJoin);
			Assert.Equal(7, peer.StrokeMiterLimit);
			Assert.Equal(WpfM.PenLineCap.Round, peer.StrokeStartLineCap);
			Assert.Equal(WpfM.PenLineCap.Square, peer.StrokeEndLineCap);
			Assert.Equal(WpfM.PenDashCap.Triangle, peer.StrokeDashCap);
			Assert.Equal(2, peer.StrokeDashOffset);
			Assert.Equal(WpfM.Stretch.UniformToFill, peer.Stretch);
			Assert.IsType<WpfS.Ellipse>(new Ellipse().Peer);
		});
	}

	[Fact]
	public void StrokeDashArray_follows_the_collection()
	{
		Run(() =>
		{
			var dashes = new DoubleCollection { 4, 2 };
			var line = new Line { X2 = 10, Stroke = new SolidColorBrush(Colors.Black), StrokeDashArray = dashes };
			var peer = (WpfS.Line)line.Peer;
			Assert.Equal(new[] { 4.0, 2.0 }, peer.StrokeDashArray!.ToArray());
			dashes.Add(1);
			Assert.Equal(3, peer.StrokeDashArray!.Count);
			Assert.Equal(10, peer.X2);
		});
	}

	[Fact]
	public void Line_maps_its_end_points()
	{
		Run(() =>
		{
			var line = new Line { X1 = 1, Y1 = 2, X2 = 3, Y2 = 4 };
			var peer = (WpfS.Line)line.Peer;
			Assert.Equal((1, 2, 3, 4), (peer.X1, peer.Y1, peer.X2, peer.Y2));
		});
	}

	[Fact]
	public void Polygon_and_Polyline_follow_their_points_and_fill_rule()
	{
		Run(() =>
		{
			var polygon = new Polygon { FillRule = FillRule.Nonzero };
			polygon.Points.Add(new Point(0, 0));
			polygon.Points.Add(new Point(10, 0));
			polygon.Points.Add(new Point(5, 8));
			var peer = (WpfS.Polygon)polygon.Peer;
			Assert.Equal(3, peer.Points.Count);
			Assert.Equal(new System.Windows.Point(5, 8), peer.Points[2]);
			Assert.Equal(WpfS.FillRule.Nonzero, peer.FillRule);
			polygon.Points.RemoveAt(0);
			Assert.Equal(2, peer.Points.Count);

			var line = new Polyline { Points = (PointCollection)XamlBindingHelper.ConvertValue(typeof(PointCollection), "1,2 3,4") };
			Assert.Equal(2, ((WpfS.Polyline)line.Peer).Points.Count);
			Assert.Equal(new System.Windows.Point(3, 4), ((WpfS.Polyline)line.Peer).Points[1]);
		});
	}

	[Fact]
	public void Path_Data_parses_the_geometry_mini_language()
	{
		Run(() =>
		{
			var path = (Path)new Path { Data = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), "M 0,0 L 40,0 40,20 0,20 Z") };
			var peer = (WpfS.Path)path.Peer;
			Assert.NotNull(peer.Data);
			var bounds = peer.Data.Bounds;
			Assert.Equal(40, bounds.Width);
			Assert.Equal(20, bounds.Height);
			Assert.Equal(40, path.Data.Bounds.Width);
		});
	}

	[Fact]
	public void The_geometry_classes_have_bounds_and_reach_a_Path()
	{
		Run(() =>
		{
			var ellipse = new EllipseGeometry { Center = new Point(10, 10), RadiusX = 5, RadiusY = 3 };
			Assert.Equal(10, ellipse.Bounds.Width);
			Assert.Equal(6, ellipse.Bounds.Height);
			var rect = new RectangleGeometry { Rect = new Rect(1, 2, 30, 40) };
			Assert.Equal(new Rect(1, 2, 30, 40), rect.Bounds);
			var line = new LineGeometry { StartPoint = new Point(0, 0), EndPoint = new Point(3, 4) };
			Assert.Equal(3, line.Bounds.Width);
			var path = new Path { Data = ellipse };
			Assert.NotNull(((WpfS.Path)path.Peer).Data);
		});
	}

	[Fact]
	public void The_XAML_string_converters_cover_the_visual_types()
	{
		Assert.Equal("Segoe UI", ((FontFamily)XamlBindingHelper.ConvertValue(typeof(FontFamily), "Segoe UI")).Source);
		var dashes = (DoubleCollection)XamlBindingHelper.ConvertValue(typeof(DoubleCollection), "4 2,1");
		Assert.Equal(new[] { 4.0, 2.0, 1.0 }, dashes.ToArray());
		Assert.Equal(new Point(1.5, 2), (Point)XamlBindingHelper.ConvertValue(typeof(Point), "1.5,2"));
		Assert.Equal(new Rect(1, 2, 3, 4), (Rect)XamlBindingHelper.ConvertValue(typeof(Rect), "1,2,3,4"));
		Assert.Equal(Stretch.UniformToFill, (Stretch)XamlBindingHelper.ConvertValue(typeof(Stretch), "UniformToFill"));
		Assert.Equal(TextTrimming.WordEllipsis, (TextTrimming)XamlBindingHelper.ConvertValue(typeof(TextTrimming), "WordEllipsis"));
		Assert.Throws<XamlParseException>(() => XamlBindingHelper.ConvertValue(typeof(PointCollection), "1,2,3"));
		var brush = (Brush)XamlBindingHelper.ConvertValue(typeof(Brush), "#80FF0000");
		Assert.Equal(Windows.UI.Color.FromArgb(0x80, 0xFF, 0, 0), ((SolidColorBrush)brush).Color);
	}

	[Fact]
	public void ColorHelper_and_Colors_round_trip()
	{
		var c = ColorHelper.FromArgb(1, 2, 3, 4);
		Assert.Equal((1, 2, 3, 4), (c.A, c.R, c.G, c.B));
		Assert.Equal(Windows.UI.Color.FromArgb(255, 255, 0, 0), Colors.Red);
		Assert.Equal(0, Colors.Transparent.A);
	}
}
