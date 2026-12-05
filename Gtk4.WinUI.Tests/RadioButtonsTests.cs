using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.System;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

public class RadioButtonsTests : GtkTestBase
{
	static void Press(RadioButtons r, VirtualKey key) =>
		r.Peer.RaiseKeyDownForTest(Microsoft.UI.Xaml.Input.KeyMap.ToWpfKey(key));

	static void Click(RadioButtons r, int index) =>
		((WpfC.Primitives.ToggleButton)((RadioButton)r.ContainerFromIndex(index)).Peer).AutomationClick();

	[Fact]
	public void Defaults_match_the_real_control()
	{
		Run(() =>
		{
			var r = new RadioButtons();
			Assert.Equal(-1, r.SelectedIndex);
			Assert.Null(r.SelectedItem);
			Assert.Equal(1, r.MaxColumns);
			Assert.Empty(r.Items);
			Assert.Null(r.Header);
			Assert.Null(r.ContainerFromIndex(0));
		});
	}

	[Fact]
	public void Items_become_radio_buttons_and_a_click_selects_one()
	{
		Run(() =>
		{
			var r = new RadioButtons();
			r.Items.Add("One");
			r.Items.Add("Two");
			r.Items.Add("Three");
			var log = new List<(object?, object?)>();
			r.SelectionChanged += (s, e) =>
				log.Add((e.RemovedItems.FirstOrDefault(), e.AddedItems.FirstOrDefault()));
			Assert.IsType<RadioButton>(r.ContainerFromIndex(1));
			Assert.Equal("Two", ((RadioButton)r.ContainerFromIndex(1)).Content);

			Click(r, 1);
			Assert.Equal(1, r.SelectedIndex);
			Assert.Equal("Two", r.SelectedItem);
			Click(r, 2);
			Assert.Equal(2, r.SelectedIndex);
			Assert.Equal("Three", r.SelectedItem);
			Assert.False(((RadioButton)r.ContainerFromIndex(1)).IsChecked);
			Assert.Equal(new (object?, object?)[] { (null, "Two"), ("Two", "Three") }, log);
		});
	}

	[Fact]
	public void SelectedIndex_and_SelectedItem_select_from_code_and_raise_SelectionChanged()
	{
		Run(() =>
		{
			var r = new RadioButtons();
			r.Items.Add("A");
			r.Items.Add("B");
			int count = 0;
			r.SelectionChanged += (s, e) => count++;
			r.SelectedIndex = 1;
			Assert.Equal("B", r.SelectedItem);
			Assert.True(((RadioButton)r.ContainerFromIndex(1)).IsChecked);
			r.SelectedItem = "A";
			Assert.Equal(0, r.SelectedIndex);
			Assert.False(((RadioButton)r.ContainerFromIndex(1)).IsChecked);
			r.SelectedIndex = 5;
			Assert.Equal(-1, r.SelectedIndex);
			Assert.Null(r.SelectedItem);
			Assert.All(Enumerable.Range(0, 2), i => Assert.NotEqual(true, ((RadioButton)r.ContainerFromIndex(i)).IsChecked));
			Assert.Equal(3, count);
			r.SelectedItem = "not an item";
			Assert.Equal(-1, r.SelectedIndex);
		});
	}

	[Fact]
	public void SelectedIndex_set_before_the_items_exist_applies_when_they_arrive()
	{
		Run(() =>
		{
			var r = new RadioButtons { SelectedIndex = 1 };
			r.Items.Add("A");
			r.Items.Add("B");
			Assert.Equal(1, r.SelectedIndex);
			Assert.Equal("B", r.SelectedItem);
		});
	}

	[Fact]
	public void ItemsSource_follows_a_collection_and_keeps_the_selected_item()
	{
		Run(() =>
		{
			var source = new ObservableCollection<string> { "x", "y", "z" };
			var r = new RadioButtons { ItemsSource = source };
			Assert.Equal(3, r.Items.Count);
			r.SelectedItem = "y";
			source.Insert(0, "w");
			Assert.Equal(2, r.SelectedIndex);
			Assert.Equal("y", r.SelectedItem);
			source.Remove("y");
			Assert.Equal(-1, r.SelectedIndex);
			Assert.Null(r.SelectedItem);
			Assert.Equal(3, Enumerable.Range(0, 3).Count(i => r.ContainerFromIndex(i) != null));
		});
	}

	[Fact]
	public void A_RadioButton_item_is_its_own_container_and_an_ItemTemplate_shapes_data_items()
	{
		Run(() =>
		{
			var own = new RadioButton { Content = "mine" };
			var r = new RadioButtons();
			r.Items.Add(own);
			Assert.Same(own, r.ContainerFromIndex(0));
			Click(r, 0);
			Assert.Same(own, r.SelectedItem);

			var templated = new RadioButtons
			{
				ItemTemplate = new DataTemplate { TreeFactory = _ => new TextBlock { Text = "templated" } },
			};
			templated.Items.Add(42);
			var button = (RadioButton)templated.ContainerFromIndex(0);
			Assert.NotNull(button.ContentTemplate);
			Assert.Equal(42, button.Content);
		});
	}

	[Fact]
	public void MaxColumns_lays_the_items_out_column_by_column()
	{
		Run(() =>
		{
			var r = new RadioButtons { MaxColumns = 2 };
			for (int i = 0; i < 5; i++)
				r.Items.Add("item " + i);
			using var h = new LayoutHarness(r, 400, 300);
			var pos = Enumerable.Range(0, 5).Select(i => h.Allocation(r.ContainerFromIndex(i))).ToList();
			// 5 items over 2 columns: 3 rows; items 0-2 in the first column, 3-4 in the second.
			Assert.True(pos[1].Y > pos[0].Y && pos[2].Y > pos[1].Y);
			Assert.Equal(pos[0].X, pos[2].X, 1);
			Assert.True(pos[3].X > pos[0].X);
			Assert.Equal(pos[0].Y, pos[3].Y, 1);
			Assert.Equal(pos[1].Y, pos[4].Y, 1);
			r.MaxColumns = 1;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(r.ContainerFromIndex(3)).X == h.Allocation(r.ContainerFromIndex(0)).X));
		});
	}

	[Fact]
	public void Header_shows_above_the_items_and_collapses_when_cleared()
	{
		Run(() =>
		{
			var r = new RadioButtons { Header = "Pick one" };
			r.Items.Add("A");
			using var h = new LayoutHarness(r, 300, 200);
			var header = h.Allocation(r.ContainerFromIndex(0));
			Assert.True(header.Y > 10, "the item sits below the header, at " + header.Y);
			r.Header = null!;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(r.ContainerFromIndex(0)).Y < 10));
		});
	}

	[Fact]
	public void Arrow_keys_move_the_selection_without_wrapping()
	{
		Run(() =>
		{
			var r = new RadioButtons();
			r.Items.Add("A");
			r.Items.Add("B");
			r.Items.Add("C");
			var count = 0;
			r.SelectionChanged += (s, e) => count++;
			Press(r, VirtualKey.Down);
			Assert.Equal(0, r.SelectedIndex);
			Press(r, VirtualKey.Down);
			Press(r, VirtualKey.Down);
			Assert.Equal(2, r.SelectedIndex);
			Press(r, VirtualKey.Down);
			Assert.Equal(2, r.SelectedIndex);
			Press(r, VirtualKey.Up);
			Assert.Equal(1, r.SelectedIndex);
			Assert.Equal(4, count);
			Press(r, VirtualKey.Left);
			Assert.Equal(1, r.SelectedIndex);
		});
	}

	[Fact]
	public void Left_and_Right_move_between_columns()
	{
		Run(() =>
		{
			var r = new RadioButtons { MaxColumns = 2 };
			for (int i = 0; i < 4; i++)
				r.Items.Add(i);
			r.SelectedIndex = 0;
			Press(r, VirtualKey.Right);
			Assert.Equal(2, r.SelectedIndex);
			Press(r, VirtualKey.Left);
			Assert.Equal(0, r.SelectedIndex);
		});
	}

	[Fact]
	public void A_disabled_control_ignores_the_keyboard()
	{
		Run(() =>
		{
			var r = new RadioButtons { IsEnabled = false };
			r.Items.Add("A");
			Press(r, VirtualKey.Down);
			Assert.Equal(-1, r.SelectedIndex);
		});
	}

	[Fact]
	public void Only_one_radio_button_of_the_group_is_checked_by_the_engine()
	{
		Run(() =>
		{
			var r = new RadioButtons();
			r.Items.Add("A");
			r.Items.Add("B");
			Click(r, 0);
			Click(r, 1);
			Assert.Equal(new bool?[] { false, true }, Enumerable.Range(0, 2).Select(i => ((RadioButton)r.ContainerFromIndex(i)).IsChecked));
			var other = new RadioButtons();
			other.Items.Add("A");
			Click(other, 0);
			Assert.Equal(1, r.SelectedIndex);
		});
	}
}
