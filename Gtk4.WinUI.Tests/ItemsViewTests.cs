using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Xunit;
using Windows.UI;

namespace Gtk4.WinUI.Tests;

/// <summary>ItemsView: items through an ItemsRepeater, with invocation and selection.</summary>
public class ItemsViewTests : GtkTestBase
{
	static DataTemplate Rows() => new DataTemplate
	{
		TreeFactory = _ => new Border
		{
			Background = new SolidColorBrush(Color.FromArgb(255, 0, 120, 200)), Height = 30,
		},
	};

	static ItemsView Make(int count = 4)
	{
		var view = new ItemsView { ItemsSource = Enumerable.Range(0, count).Select(i => "item " + i).ToList() };
		view.ItemTemplate = Rows();
		return view;
	}

	[Fact]
	public void Defaults()
	{
		Run(() =>
		{
			var view = new ItemsView();
			Assert.Equal(ItemsViewSelectionMode.Single, view.SelectionMode);
			Assert.False(view.IsItemInvokedEnabled);
			Assert.Equal(-1, view.CurrentItemIndex);
			Assert.Null(view.SelectedItem);
			Assert.Empty(view.SelectedItems);
			Assert.IsType<StackLayout>(view.Layout);
		});
	}

	[Fact]
	public void Items_are_laid_out_by_the_layout_in_a_real_window()
	{
		Run(() =>
		{
			var view = Make();
			using var harness = new LayoutHarness(view, 200, 300);
			Assert.True(LayoutHarness.Pump(() => view.Peer.ActualHeight > 0));
			var repeater = FindRepeater(view);
			Assert.Equal(4, repeater.ItemsSourceView.Count);
			var first = harness.Allocation(repeater.TryGetElement(0));
			var second = harness.Allocation(repeater.TryGetElement(1));
			Assert.Equal(30, first.Height, 1);
			Assert.Equal(30, second.Y - first.Y, 1);
		});
	}

	static ItemsRepeater FindRepeater(ItemsView view) =>
		view.ScrollView.LogicalChildrenForTests().OfType<ItemsRepeater>().Single();

	[Fact]
	public void Selection_follows_the_mode_and_raises_SelectionChanged()
	{
		Run(() =>
		{
			var view = Make();
			int changes = 0;
			view.SelectionChanged += (s, e) => changes++;
			view.Select(2);
			Assert.True(view.IsSelected(2));
			Assert.Equal("item 2", view.SelectedItem);
			view.Select(1);
			Assert.False(view.IsSelected(2));
			Assert.Equal(new object[] { "item 1" }, view.SelectedItems.ToArray());
			Assert.Equal(2, changes);
			view.Select(1);
			Assert.Equal(2, changes);

			view.SelectionMode = ItemsViewSelectionMode.Multiple;
			view.Select(3);
			Assert.Equal(new object[] { "item 1", "item 3" }, view.SelectedItems.ToArray());
			view.InvertSelection();
			Assert.Equal(new object[] { "item 0", "item 2" }, view.SelectedItems.ToArray());
			view.SelectAll();
			Assert.Equal(4, view.SelectedItems.Count);
			view.Deselect(0);
			Assert.False(view.IsSelected(0));
			view.DeselectAll();
			Assert.Null(view.SelectedItem);

			view.SelectionMode = ItemsViewSelectionMode.None;
			view.Select(0);
			Assert.Empty(view.SelectedItems);
			Assert.Throws<ArgumentOutOfRangeException>(() => view.Select(9));
		});
	}

	[Fact]
	public void Going_back_to_Single_keeps_one_item_and_SelectAll_needs_a_multiple_mode()
	{
		Run(() =>
		{
			var view = Make();
			view.SelectAll();
			Assert.Empty(view.SelectedItems);
			view.SelectionMode = ItemsViewSelectionMode.Extended;
			view.SelectAll();
			view.SelectionMode = ItemsViewSelectionMode.Single;
			Assert.Equal(new object[] { "item 0" }, view.SelectedItems.ToArray());
		});
	}

	[Fact]
	public void A_tap_invokes_sets_the_current_item_and_selects_by_mode()
	{
		Run(() =>
		{
			var view = Make();
			var invoked = new List<object>();
			view.ItemInvoked += (s, e) => invoked.Add(e.InvokedItem);
			var repeater = FindRepeater(view);

			view.HandleElementTap(repeater.TryGetElement(1), false, false);
			Assert.Empty(invoked);
			Assert.Equal(1, view.CurrentItemIndex);
			Assert.True(view.IsSelected(1));

			view.IsItemInvokedEnabled = true;
			view.HandleElementTap(repeater.TryGetElement(2), false, false);
			Assert.Equal(new object[] { "item 2" }, invoked.ToArray());

			view.SelectionMode = ItemsViewSelectionMode.Extended;
			view.HandleElementTap(repeater.TryGetElement(0), false, false);
			view.HandleElementTap(repeater.TryGetElement(2), false, true);
			Assert.Equal(3, view.SelectedItems.Count);
			view.HandleElementTap(repeater.TryGetElement(1), true, false);
			Assert.Equal(new object[] { "item 0", "item 2" }, view.SelectedItems.ToArray());
		});
	}

	[Fact]
	public void Removing_a_selected_item_drops_it_from_the_selection()
	{
		Run(() =>
		{
			var data = new System.Collections.ObjectModel.ObservableCollection<string> { "a", "b", "c" };
			var view = new ItemsView { ItemsSource = data, ItemTemplate = Rows() };
			view.Select(1);
			data.RemoveAt(1);
			Assert.Null(view.SelectedItem);
			view.Select(1);
			data.Insert(0, "z");
			Assert.Equal(new object[] { "c" }, view.SelectedItems.ToArray());
		});
	}
}
