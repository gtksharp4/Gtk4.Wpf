using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class CollectionViewSourceTests : GtkTestBase
{
	sealed class Group : ObservableCollection<string>
	{
		public Group(string key, params string[] items) : base(items)
		{
			Key = key;
		}

		public string Key { get; }
	}

	sealed class Holder
	{
		public Holder(string name, params string[] items)
		{
			Name = name;
			Items = new ObservableCollection<string>(items);
		}

		public string Name { get; }

		public ObservableCollection<string> Items { get; }
	}

	sealed class Incremental : ObservableCollection<int>, ISupportIncrementalLoading
	{
		public bool HasMoreItems { get; set; } = true;

		public IAsyncOperation<LoadMoreItemsResult> LoadMoreItemsAsync(uint count)
		{
			for (int i = 0; i < count; i++)
				Add(Count);
			if (Count >= 6)
				HasMoreItems = false;
			return Task.FromResult(new LoadMoreItemsResult(count)).AsAsyncOperation();
		}
	}

	[Fact]
	public void A_plain_source_gives_a_flat_view_that_follows_the_collection()
	{
		Run(() =>
		{
			var data = new ObservableCollection<string> { "a", "b" };
			var cvs = new CollectionViewSource { Source = data };
			var view = cvs.View;
			Assert.Equal(new object[] { "a", "b" }, view.ToArray());
			Assert.Null(view.CollectionGroups);
			var resets = 0;
			view.VectorChanged += (s, e) => resets++;
			data.Add("c");
			Assert.Equal(3, view.Count);
			Assert.Equal(1, resets);
			Assert.Same(view, cvs.View);
		});
	}

	[Fact]
	public void There_is_no_view_without_a_source_and_changing_the_source_makes_a_new_view()
	{
		Run(() =>
		{
			var cvs = new CollectionViewSource();
			Assert.Null(cvs.View);
			cvs.Source = new[] { "x" };
			var first = cvs.View!;
			Assert.Single(first);
			cvs.Source = new[] { "y", "z" };
			Assert.NotSame(first, cvs.View);
			Assert.Equal(2, cvs.View!.Count);
			cvs.IsSourceGrouped = false;
			Assert.Equal(2, cvs.View!.Count);
		});
	}

	[Fact]
	public void A_grouped_source_flattens_the_items_and_exposes_the_groups()
	{
		Run(() =>
		{
			var groups = new ObservableCollection<Group>
			{
				new Group("A", "apple", "avocado"), new Group("B", "banana"),
			};
			var cvs = new CollectionViewSource { Source = groups, IsSourceGrouped = true };
			Assert.Equal(new object[] { "apple", "avocado", "banana" }, cvs.View.ToArray());
			var view = cvs.View.CollectionGroups.Cast<ICollectionViewGroup>().ToList();
			Assert.Equal(2, view.Count);
			Assert.Equal("A", ((Group)view[0].Group).Key);
			Assert.Equal(new object[] { "apple", "avocado" }, view[0].GroupItems.ToArray());
		});
	}

	[Fact]
	public void ItemsPath_names_the_property_that_holds_a_groups_items()
	{
		Run(() =>
		{
			var groups = new[] { new Holder("X", "1", "2"), new Holder("Y", "3") };
			var cvs = new CollectionViewSource
			{
				Source = groups, IsSourceGrouped = true, ItemsPath = new PropertyPath("Items"),
			};
			Assert.Equal(new object[] { "1", "2", "3" }, cvs.View.ToArray());
			Assert.Equal("Y", ((Holder)cvs.View.CollectionGroups.Cast<ICollectionViewGroup>().Last().Group).Name);
		});
	}

	[Fact]
	public void Group_changes_update_the_flat_view_and_the_group_list()
	{
		Run(() =>
		{
			var a = new Group("A", "apple");
			var groups = new ObservableCollection<Group> { a };
			var cvs = new CollectionViewSource { Source = groups, IsSourceGrouped = true };
			var view = cvs.View;
			var groupResets = 0;
			view.CollectionGroups.VectorChanged += (s, e) => groupResets++;
			a.Add("avocado");
			Assert.Equal(new object[] { "apple", "avocado" }, view.ToArray());
			groups.Add(new Group("B", "banana"));
			Assert.Equal(new object[] { "apple", "avocado", "banana" }, view.ToArray());
			Assert.Equal(2, view.CollectionGroups.Count);
			groups.RemoveAt(0);
			Assert.Equal(new object[] { "banana" }, view.ToArray());
			Assert.Equal(1, view.CollectionGroups.Count);
			Assert.True(groupResets >= 3);
		});
	}

	[Fact]
	public void The_current_item_moves_and_is_kept_across_changes_and_a_handler_can_cancel_it()
	{
		Run(() =>
		{
			var data = new ObservableCollection<string> { "a", "b", "c" };
			var view = new CollectionViewSource { Source = data }.View;
			Assert.Equal(0, view.CurrentPosition);
			Assert.Equal("a", view.CurrentItem);
			var changed = 0;
			view.CurrentChanged += (s, e) => changed++;
			Assert.True(view.MoveCurrentToNext());
			Assert.True(view.MoveCurrentTo("c"));
			Assert.False(view.MoveCurrentToNext());
			Assert.True(view.IsCurrentAfterLast);
			Assert.True(view.MoveCurrentToFirst());
			Assert.False(view.MoveCurrentToPrevious());
			Assert.True(view.IsCurrentBeforeFirst);
			Assert.False(view.MoveCurrentToPosition(9));
			Assert.False(view.MoveCurrentTo("zzz"));
			Assert.True(changed >= 5);
			view.MoveCurrentToPosition(2);
			data.Insert(0, "z");
			Assert.Equal("c", view.CurrentItem);
			Assert.Equal(3, view.CurrentPosition);
			view.CurrentChanging += (s, e) => e.Cancel = true;
			Assert.False(view.MoveCurrentToFirst());
			Assert.Equal(3, view.CurrentPosition);
		});
	}

	[Fact]
	public void A_view_is_read_only()
	{
		Run(() =>
		{
			var view = new CollectionViewSource { Source = new[] { "a" } }.View;
			Assert.True(view.IsReadOnly);
			Assert.Throws<NotSupportedException>(() => view.Add("b"));
			Assert.Throws<NotSupportedException>(() => view[0] = "b");
		});
	}

	[Fact]
	public void Incremental_loading_goes_through_to_the_source_and_refreshes_the_view()
	{
		Run(() =>
		{
			var source = new Incremental { 0, 1 };
			var view = new CollectionViewSource { Source = source }.View;
			Assert.True(view.HasMoreItems);
			var result = view.LoadMoreItemsAsync(4).Get();
			Assert.Equal(4u, result.Count);
			Assert.Equal(6, view.Count);
			Assert.False(view.HasMoreItems);
		});
	}

	[Fact]
	public void LoadMoreItemsAsync_throws_when_the_source_cannot_load_more()
	{
		Run(() =>
		{
			var view = new CollectionViewSource { Source = new[] { "a" } }.View;
			Assert.False(view.HasMoreItems);
			Assert.Throws<InvalidOperationException>(() => view.LoadMoreItemsAsync(1));
		});
	}

	[Fact]
	public void A_ListView_shows_the_flattened_view_when_its_ItemsSource_is_the_CollectionViewSource()
	{
		Run(() =>
		{
			var a = new Group("A", "apple");
			var groups = new ObservableCollection<Group> { a, new Group("B", "banana") };
			var cvs = new CollectionViewSource { Source = groups, IsSourceGrouped = true };
			var list = new ListView { ItemsSource = cvs };
			Assert.Equal(2, list.Items.Count);
			a.Add("avocado");
			Assert.Equal(new object[] { "apple", "avocado", "banana" }, list.Items.ToArray());
			Assert.Equal(3, list.Items.Count);
			list.ItemsSource = cvs.View;
			Assert.Equal(3, list.Items.Count);
		});
	}

	[Fact]
	public void A_ListView_bound_to_an_empty_CollectionViewSource_follows_a_later_Source()
	{
		Run(() =>
		{
			var cvs = new CollectionViewSource();
			var list = new ListView { ItemsSource = cvs };
			Assert.Empty(list.Items);
			var data = new ObservableCollection<string> { "a", "b" };
			cvs.Source = data;
			Assert.Equal(new object[] { "a", "b" }, list.Items.ToArray());
			data.Add("c");
			Assert.Equal(3, list.Items.Count);
			var groups = new ObservableCollection<Group> { new Group("G", "x", "y") };
			cvs.IsSourceGrouped = true;
			cvs.Source = groups;
			Assert.Equal(new object[] { "x", "y" }, list.Items.ToArray());
			cvs.Source = null!;
			Assert.Empty(list.Items);
			list.ItemsSource = null!;
			cvs.Source = data;
			Assert.Empty(list.Items);
		});
	}

	[Fact]
	public void ViewProperty_changes_are_observable()
	{
		Run(() =>
		{
			var cvs = new CollectionViewSource();
			var seen = 0;
			cvs.RegisterPropertyChangedCallback(CollectionViewSource.ViewProperty, (o, p) => seen++);
			Assert.Null(cvs.GetValue(CollectionViewSource.ViewProperty));
			cvs.Source = new[] { "a" };
			Assert.Equal(1, seen);
			Assert.Same(cvs.View, cvs.GetValue(CollectionViewSource.ViewProperty));
			Assert.NotNull(cvs.View);
		});
	}
}
