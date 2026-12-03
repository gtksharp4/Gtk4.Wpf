using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class PivotTests : GtkTestBase
{
	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	static PivotItem Page(string header, UIElement? content = null) =>
		new PivotItem { Header = header, Content = content ?? new Border { Height = 20 } };

	static void Log(Pivot pivot, List<string> log)
	{
		pivot.SelectionChanged += (s, e) => log.Add("selection:" + Name(e.RemovedItems) + ">" + Name(e.AddedItems));
		pivot.PivotItemUnloading += (s, e) => log.Add("unloading:" + e.Item.Header);
		pivot.PivotItemUnloaded += (s, e) => log.Add("unloaded:" + e.Item.Header);
		pivot.PivotItemLoading += (s, e) => log.Add("loading:" + e.Item.Header);
		pivot.PivotItemLoaded += (s, e) => log.Add("loaded:" + e.Item.Header);
	}

	static string Name(IList<object> items) =>
		items.Count == 0 ? "-" : items[0] is PivotItem p ? (string)p.Header : items[0].ToString()!;

	[Fact]
	public void The_first_page_is_selected_and_only_its_content_is_shown()
	{
		Run(() =>
		{
			var one = new Border { Height = 20, Name = "One" };
			var two = new Border { Height = 20, Name = "Two" };
			var pivot = new Pivot();
			var a = Page("A", one);
			var b = Page("B", two);
			pivot.Items.Add(a);
			pivot.Items.Add(b);
			Assert.Equal(0, pivot.SelectedIndex);
			Assert.Same(a, pivot.SelectedItem);
			using var h = new LayoutHarness(pivot, 400, 200);
			Assert.True(LayoutHarness.Pump(() => one.Peer.Widget.IsMapped), "page A shown");
			Assert.False(two.Peer.IsLoaded && two.Peer.Widget.IsMapped, "page B hidden");

			pivot.SelectedIndex = 1;
			Assert.Same(b, pivot.SelectedItem);
			Assert.True(LayoutHarness.Pump(() => two.Peer.Widget.IsMapped && !one.Peer.Widget.IsMapped));
		});
	}

	[Fact]
	public void Tapping_a_header_selects_its_page_and_the_events_come_in_order()
	{
		Run(() =>
		{
			var pivot = new Pivot();
			pivot.Items.Add(Page("A"));
			pivot.Items.Add(Page("B"));
			var log = new List<string>();
			Log(pivot, log);
			Tap(pivot.HeaderElement(1));
			Assert.Equal(1, pivot.SelectedIndex);
			Assert.Equal(
				new[] { "selection:A>B", "unloading:A", "unloaded:A", "loading:B", "loaded:B" }, log);
			log.Clear();
			pivot.SelectedItem = pivot.Items[0];
			Assert.Equal(0, pivot.SelectedIndex);
			Assert.Equal(new[] { "selection:B>A", "unloading:B", "unloaded:B", "loading:A", "loaded:A" }, log);
		});
	}

	[Fact]
	public void IsLocked_shows_only_the_selected_header_and_ignores_taps()
	{
		Run(() =>
		{
			var pivot = new Pivot { IsLocked = true };
			pivot.Items.Add(Page("A"));
			pivot.Items.Add(Page("B"));
			using var h = new LayoutHarness(pivot, 400, 200);
			Assert.True(LayoutHarness.Pump(() => pivot.HeaderElement(0).Peer.Widget.IsMapped));
			Assert.False(pivot.HeaderElement(1).Peer.Widget.IsMapped);
			Tap(pivot.HeaderElement(1));
			Assert.Equal(0, pivot.SelectedIndex);
			pivot.IsLocked = false;
			Assert.True(LayoutHarness.Pump(() => pivot.HeaderElement(1).Peer.Widget.IsMapped));
			Tap(pivot.HeaderElement(1));
			Assert.Equal(1, pivot.SelectedIndex);
		});
	}

	[Fact]
	public void Headers_are_laid_out_in_a_row_above_the_content_with_Title_and_side_headers()
	{
		Run(() =>
		{
			var pivot = new Pivot { Title = "My pivot", LeftHeader = new Border { Width = 30, Height = 10 } };
			var body = new Border { Height = 20 };
			pivot.Items.Add(Page("Alpha", body));
			pivot.Items.Add(Page("Beta"));
			using var h = new LayoutHarness(pivot, 500, 300);
			Assert.True(LayoutHarness.Pump(() => body.Peer.Widget.IsMapped && h.Allocation(body).Height > 0));
			var a = h.Allocation(pivot.HeaderElement(0));
			var b = h.Allocation(pivot.HeaderElement(1));
			Assert.True(b.X >= a.X + a.Width - 1, $"side by side {a} {b}");
			Assert.True(a.X >= 30, "after the left header");
			Assert.True(h.Allocation(body).Y >= a.Y + a.Height - 1, "content below the headers");
			Assert.True(a.Y > 0, "below the title");
		});
	}

	[Fact]
	public void ItemsSource_uses_the_data_as_header_and_content_through_the_templates()
	{
		Run(() =>
		{
			var people = new ObservableCollection<Person>
			{
				new Person { Name = "Ann" }, new Person { Name = "Bob" },
			};
			var header = new DataTemplate();
			header.TreeFactory = _ =>
			{
				var text = new TextBlock();
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
				return text;
			};
			var content = new DataTemplate();
			content.TreeFactory = _ =>
			{
				var text = new TextBlock();
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Id") });
				return text;
			};
			var pivot = new Pivot { HeaderTemplate = header, ItemTemplate = content, ItemsSource = people };
			Assert.Same(people[0], pivot.SelectedItem);
			Assert.Equal(0, pivot.SelectedIndex);
			var page = (PivotItem)pivot.ContainerFromIndex(1);
			Assert.Same(people[1], page.Header);
			Assert.Same(people[1], page.Content);

			people.RemoveAt(0);
			Assert.Single(pivot.Items);
			Assert.Same(people[0], pivot.SelectedItem);
			people.Add(new Person { Name = "Cy" });
			pivot.SelectedItem = people[1];
			Assert.Equal(1, pivot.SelectedIndex);
		});
	}

	[Fact]
	public void Removing_the_selected_page_selects_its_neighbour_and_a_selection_made_early_is_kept()
	{
		Run(() =>
		{
			var pivot = new Pivot { SelectedIndex = 1 };
			var a = Page("A");
			var b = Page("B");
			var c = Page("C");
			pivot.Items.Add(a);
			Assert.Null(pivot.SelectedItem);
			pivot.Items.Add(b);
			pivot.Items.Add(c);
			Assert.Same(b, pivot.SelectedItem);
			pivot.Items.Remove(b);
			Assert.Equal(1, pivot.SelectedIndex);
			Assert.Same(c, pivot.SelectedItem);
			pivot.Items.Remove(c);
			Assert.Equal(0, pivot.SelectedIndex);
			Assert.Same(a, pivot.SelectedItem);
			pivot.Items.Clear();
			Assert.Equal(-1, pivot.SelectedIndex);
		});
	}

	[Fact]
	public void The_slide_in_group_is_an_attached_property_and_the_stored_properties_keep_their_values()
	{
		Run(() =>
		{
			var border = new Border();
			Assert.Equal(PivotSlideInAnimationGroup.Default, Pivot.GetSlideInAnimationGroup(border));
			Pivot.SetSlideInAnimationGroup(border, PivotSlideInAnimationGroup.GroupTwo);
			Assert.Equal(PivotSlideInAnimationGroup.GroupTwo, Pivot.GetSlideInAnimationGroup(border));
			var pivot = new Pivot { IsHeaderItemsCarouselEnabled = false };
			Assert.False(pivot.IsHeaderItemsCarouselEnabled);
			Assert.Equal(PivotHeaderFocusVisualPlacement.ItemHeaders, pivot.HeaderFocusVisualPlacement);
		});
	}
}
