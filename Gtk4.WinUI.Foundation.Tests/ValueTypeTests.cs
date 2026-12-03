using System;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Foundation;
using Windows.Graphics;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public class ValueTypeTests
{
	[Fact]
	public void Thickness_uniform_and_four_value_constructors()
	{
		Assert.Equal(new Thickness(2, 2, 2, 2), new Thickness(2));
		var t = new Thickness(1, 2, 3, 4);
		Assert.Equal((1.0, 2.0, 3.0, 4.0), (t.Left, t.Top, t.Right, t.Bottom));
	}

	[Fact]
	public void CornerRadius_constructors_and_equality()
	{
		Assert.Equal(new CornerRadius(3), new CornerRadius(3, 3, 3, 3));
		Assert.NotEqual(new CornerRadius(3), new CornerRadius(3, 3, 3, 4));
	}

	[Fact]
	public void GridLength_kinds()
	{
		Assert.True(GridLength.Auto.IsAuto);
		Assert.Equal(GridUnitType.Auto, GridLength.Auto.GridUnitType);
		var star = new GridLength(2, GridUnitType.Star);
		Assert.True(star.IsStar);
		Assert.Equal(2.0, star.Value);
		var pixels = new GridLength(40);
		Assert.True(pixels.IsAbsolute);
		Assert.Equal(40.0, pixels.Value);
		Assert.Equal("2*", star.ToString());
	}

	[Fact]
	public void GridLength_rejects_negative_and_nan()
	{
		Assert.Throws<ArgumentException>(() => new GridLength(-1));
		Assert.Throws<ArgumentException>(() => new GridLength(double.NaN));
	}

	[Fact]
	public void GridUnitType_values_match_WinUI()
	{
		Assert.Equal(new[] { 0, 1, 2 }, new[] { (int)GridUnitType.Auto, (int)GridUnitType.Pixel, (int)GridUnitType.Star });
	}

	[Fact]
	public void Point_stores_double_coordinates()
	{
		var p = new Point(1.5f, 2.5f);
		Assert.Equal((1.5, 2.5), (p.X, p.Y));
		Assert.Equal(new Point(1.5, 2.5), p);
	}

	[Fact]
	public void Size_Empty_and_validation()
	{
		Assert.True(Size.Empty.IsEmpty);
		Assert.False(new Size(0, 0).IsEmpty);
		Assert.Throws<ArgumentException>(() => new Size(-1, 0));
		Assert.Throws<InvalidOperationException>(() =>
		{
			var empty = Size.Empty;
			empty.Width = 1;
		});
	}

	[Fact]
	public void Rect_edges_contains_intersect_union()
	{
		var rect = new Rect(10, 20, 30, 40);
		Assert.Equal((10.0, 20.0, 40.0, 60.0), (rect.Left, rect.Top, rect.Right, rect.Bottom));
		Assert.True(rect.Contains(new Point(10, 20)));
		Assert.True(rect.Contains(new Point(40, 60)));
		Assert.False(rect.Contains(new Point(41, 60)));

		var other = new Rect(30, 40, 30, 40);
		var intersection = rect;
		intersection.Intersect(other);
		Assert.Equal(new Rect(30, 40, 10, 20), intersection);

		var union = rect;
		union.Union(other);
		Assert.Equal(new Rect(10, 20, 50, 60), union);

		var apart = rect;
		apart.Intersect(new Rect(100, 100, 1, 1));
		Assert.True(apart.IsEmpty);
	}

	[Fact]
	public void Rect_from_points_and_from_location_and_size()
	{
		Assert.Equal(new Rect(1, 2, 3, 4), new Rect(new Point(4, 6), new Point(1, 2)));
		Assert.Equal(new Rect(1, 2, 3, 4), new Rect(new Point(1, 2), new Size(3, 4)));
		Assert.True(new Rect(new Point(1, 2), Size.Empty).IsEmpty);
	}

	[Fact]
	public void Rect_union_with_a_point_grows_it()
	{
		var rect = new Rect(0, 0, 1, 1);
		rect.Union(new Point(5, 5));
		Assert.Equal(new Rect(0, 0, 5, 5), rect);
	}

	[Fact]
	public void Color_FromArgb_and_ColorHelper_agree()
	{
		var c = Color.FromArgb(1, 2, 3, 4);
		Assert.Equal((1, 2, 3, 4), (c.A, c.R, c.G, c.B));
		Assert.Equal(c, ColorHelper.FromArgb(1, 2, 3, 4));
	}

	[Fact]
	public void Named_colours()
	{
		Assert.Equal(Color.FromArgb(0, 255, 255, 255), Colors.Transparent);
		Assert.Equal(Color.FromArgb(255, 255, 0, 0), Colors.Red);
		Assert.Equal(Color.FromArgb(255, 0x1E, 0x90, 0xFF), Colors.DodgerBlue);
		Assert.Equal(Color.FromArgb(255, 0x80, 0x80, 0x80), Colors.Gray);
	}

	[Fact]
	public void FontWeights_use_the_OpenType_weights()
	{
		Assert.Equal(400, FontWeights.Normal.Weight);
		Assert.Equal(700, FontWeights.Bold.Weight);
		Assert.Equal(100, FontWeights.Thin.Weight);
		Assert.Equal(950, FontWeights.ExtraBlack.Weight);
	}

	[Fact]
	public void Graphics_structs_carry_their_fields()
	{
		Assert.Equal((3, 4), (new SizeInt32(3, 4).Width, new SizeInt32(3, 4).Height));
		Assert.Equal((1, 2), (new PointInt32(1, 2).X, new PointInt32(1, 2).Y));
		var r = new RectInt32(1, 2, 3, 4);
		Assert.Equal((1, 2, 3, 4), (r.X, r.Y, r.Width, r.Height));
	}

	[Fact]
	public void Package_Current_derives_an_identity_without_a_package()
	{
		// Phase 6: the layer derives a stable identity for an unpackaged app instead of throwing (see PackageTests).
		Assert.False(string.IsNullOrEmpty(Package.Current.Id.FamilyName));
	}

	[Fact]
	public void Activation_enum_values_match_WinRT()
	{
		Assert.Equal(0, (int)ActivationKind.Launch);
		Assert.Equal(4, (int)ApplicationExecutionState.ClosedByUser);
		Assert.Equal(2, (int)ApplicationExecutionState.Suspended);
	}
}
