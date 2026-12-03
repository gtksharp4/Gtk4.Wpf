using System.Linq;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class RatingControlTests : GtkTestBase
{
	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	[Fact]
	public void Defaults_match_the_real_control()
	{
		Run(() =>
		{
			var r = new RatingControl();
			Assert.Equal(-1, r.Value);
			Assert.Equal(5, r.MaxRating);
			Assert.Equal(-1, r.PlaceholderValue);
			Assert.True(r.IsClearEnabled);
			Assert.False(r.IsReadOnly);
			Assert.Equal(5, r.Items.Count);
			Assert.All(r.Items, i => Assert.Equal("\u2606", i.Text));
		});
	}

	[Fact]
	public void Tapping_an_item_sets_the_value_and_tapping_it_again_clears_it()
	{
		Run(() =>
		{
			var r = new RatingControl();
			var seen = new List<double>();
			r.ValueChanged += (s, e) => seen.Add(s.Value);
			Tap(r.Items[2]);
			Assert.Equal(3, r.Value);
			Assert.Equal(new[] { "\u2605", "\u2605", "\u2605", "\u2606", "\u2606" }, r.Items.Select(i => i.Text));
			Tap(r.Items[2]);
			Assert.Equal(-1, r.Value);
			Assert.Equal(new double[] { 3, -1 }, seen);
		});
	}

	[Fact]
	public void IsClearEnabled_false_keeps_the_value_on_a_second_tap()
	{
		Run(() =>
		{
			var r = new RatingControl { IsClearEnabled = false };
			Tap(r.Items[1]);
			Tap(r.Items[1]);
			Assert.Equal(2, r.Value);
		});
	}

	[Fact]
	public void IsReadOnly_and_disabled_ignore_input()
	{
		Run(() =>
		{
			var r = new RatingControl { Value = 2, IsReadOnly = true };
			Tap(r.Items[4]);
			Assert.Equal(2, r.Value);
			r.IsReadOnly = false;
			r.IsEnabled = false;
			Tap(r.Items[4]);
			Assert.Equal(2, r.Value);
		});
	}

	[Fact]
	public void Value_is_clamped_to_MaxRating_and_MaxRating_cannot_drop_below_one()
	{
		Run(() =>
		{
			var r = new RatingControl();
			var count = 0;
			r.ValueChanged += (s, e) => count++;
			r.Value = 9;
			Assert.Equal(5, r.Value);
			Assert.Equal(0, count);
			r.Value = -7;
			Assert.Equal(-1, r.Value);
			r.Value = 4;
			r.MaxRating = 3;
			Assert.Equal(3, r.Value);
			Assert.Equal(3, r.Items.Count);
			r.MaxRating = 0;
			Assert.Equal(1, r.MaxRating);
			Assert.Single(r.Items);
			Assert.Equal(1, r.Value);
		});
	}

	[Fact]
	public void PlaceholderValue_shows_only_while_there_is_no_value()
	{
		Run(() =>
		{
			var r = new RatingControl { PlaceholderValue = 2.4 };
			var shown = r.Items.Select(i => i.Text).ToArray();
			Assert.Equal(new[] { "\u2605", "\u2605", "\u2606", "\u2606", "\u2606" }, shown);
			r.Value = 1;
			Assert.Equal(new[] { "\u2605", "\u2606", "\u2606", "\u2606", "\u2606" }, r.Items.Select(i => i.Text));
		});
	}

	[Fact]
	public void ItemInfo_glyphs_replace_the_stars()
	{
		Run(() =>
		{
			var r = new RatingControl
			{
				MaxRating = 3, Value = 2,
				ItemInfo = new RatingItemFontInfo { Glyph = "A", UnsetGlyph = "B" },
			};
			Assert.Equal(new[] { "A", "A", "B" }, r.Items.Select(i => i.Text));
		});
	}

	[Fact]
	public void Arrow_keys_step_the_value_inside_the_range()
	{
		Run(() =>
		{
			var r = new RatingControl { InitialSetValue = 2, IsClearEnabled = false };
			r.Peer.RaiseKeyDownForTest(WpfInput.Key.Right);
			Assert.Equal(2, r.Value);
			r.Peer.RaiseKeyDownForTest(WpfInput.Key.Right);
			Assert.Equal(3, r.Value);
			r.Peer.RaiseKeyDownForTest(WpfInput.Key.Left);
			r.Peer.RaiseKeyDownForTest(WpfInput.Key.Left);
			r.Peer.RaiseKeyDownForTest(WpfInput.Key.Left);
			Assert.Equal(1, r.Value);
		});
	}

	[Fact]
	public void Left_from_one_clears_the_value_and_raises_ValueChanged_once()
	{
		Run(() =>
		{
			var r = new RatingControl { Value = 1 };
			var count = 0;
			r.ValueChanged += (s, e) => count++;
			r.Peer.RaiseKeyDownForTest(WpfInput.Key.Left);
			Assert.Equal(-1, r.Value);
			Assert.Equal(1, count);
		});
	}

	[Fact]
	public void Small_positive_values_coerce_to_one()
	{
		Run(() =>
		{
			var r = new RatingControl { Value = 0.5 };
			Assert.Equal(1, r.Value);
		});
	}

	[Fact]
	public void Caption_is_shown_beside_the_items()
	{
		Run(() =>
		{
			var r = new RatingControl { Caption = "Rate" };
			using var h = new LayoutHarness(r, 300, 60);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(r.Items[0]).Width > 0));
			Assert.True(h.Allocation(r.Items[4]).X > h.Allocation(r.Items[0]).X);
		});
	}
}
