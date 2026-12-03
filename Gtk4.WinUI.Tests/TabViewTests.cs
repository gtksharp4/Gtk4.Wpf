using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Windows.System;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class TabViewTests : GtkTestBase
{
	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	static TabViewItem Tab(string header, UIElement? content = null) =>
		new TabViewItem { Header = header, Content = content ?? new Border() };

	[Fact]
	public void The_first_tab_added_is_selected_and_SelectionChanged_reports_it()
	{
		Run(() =>
		{
			var view = new TabView();
			var log = new List<string>();
			view.SelectionChanged += (s, e) =>
				log.Add($"+{e.AddedItems.Count}-{e.RemovedItems.Count}");
			var a = Tab("A");
			var b = Tab("B");
			view.TabItems.Add(a);
			view.TabItems.Add(b);
			Assert.Equal(0, view.SelectedIndex);
			Assert.Same(a, view.SelectedItem);
			Assert.True(a.IsSelected);
			Assert.False(b.IsSelected);
			Assert.Equal(new[] { "+1-0" }, log);
			Assert.Same(b, view.ContainerFromIndex(1));
			Assert.Same(a, view.ContainerFromItem(a));
		});
	}

	[Fact]
	public void Setting_SelectedIndex_or_SelectedItem_switches_the_tab_and_the_content()
	{
		Run(() =>
		{
			var one = new Border { Name = "One", Height = 20 };
			var two = new Border { Name = "Two", Height = 20 };
			var view = new TabView();
			var a = Tab("A", one);
			var b = Tab("B", two);
			view.TabItems.Add(a);
			view.TabItems.Add(b);
			var log = new List<string>();
			view.SelectionChanged += (s, e) => log.Add(
				((TabViewItem)e.RemovedItems.Single()).Header + ">" + ((TabViewItem)e.AddedItems.Single()).Header);
			using var h = new LayoutHarness(view, 400, 200);
			Assert.True(LayoutHarness.Pump(() => one.Peer.Widget.IsMapped), "first content shown");
			Assert.False(two.Peer.IsLoaded && two.Peer.Widget.IsMapped, "second content hidden");

			view.SelectedIndex = 1;
			Assert.Same(b, view.SelectedItem);
			Assert.True(b.IsSelected);
			Assert.False(a.IsSelected);
			Assert.True(LayoutHarness.Pump(() => two.Peer.Widget.IsMapped), "second content shown");
			Assert.False(one.Peer.IsLoaded && one.Peer.Widget.IsMapped);

			view.SelectedItem = a;
			Assert.Equal(0, view.SelectedIndex);
			Assert.Equal(new[] { "A>B", "B>A" }, log);
		});
	}

	[Fact]
	public void Tapping_a_tab_selects_it_and_the_close_button_raises_the_close_requests()
	{
		Run(() =>
		{
			var view = new TabView();
			var a = Tab("A");
			var b = Tab("B");
			view.TabItems.Add(a);
			view.TabItems.Add(b);
			Tap(view.TabElement(1));
			Assert.Equal(1, view.SelectedIndex);

			var log = new List<string>();
			a.CloseRequested += (s, e) => log.Add("item:" + e.Tab.Header);
			view.TabCloseRequested += (s, e) => log.Add("view:" + e.Tab.Header + ":" + ReferenceEquals(e.Item, e.Tab));
			// Auto overlay mode: the close button of the selected tab is shown, closing never removes the tab.
			Tap(view.CloseElement(1));
			Assert.Equal(new[] { "view:B:True" }, log);
			Assert.Equal(2, view.TabItems.Count);
			log.Clear();
			view.SelectedIndex = 0;
			Tap(view.CloseElement(0));
			Assert.Equal(new[] { "item:A", "view:A:True" }, log);
		});
	}

	[Fact]
	public void A_close_button_is_shown_per_IsClosable_and_CloseButtonOverlayMode()
	{
		Run(() =>
		{
			var view = new TabView();
			var a = Tab("A");
			var b = Tab("B");
			var c = Tab("C");
			c.IsClosable = false;
			view.TabItems.Add(a);
			view.TabItems.Add(b);
			view.TabItems.Add(c);
			using var h = new LayoutHarness(view, 500, 200);
			Assert.True(LayoutHarness.Pump(() => view.CloseElement(0).Peer.Widget.IsMapped), "selected tab closes");
			Assert.False(view.CloseElement(1).Peer.IsLoaded && view.CloseElement(1).Peer.Widget.IsMapped,
				"Auto: an unselected tab has no close button");

			view.CloseButtonOverlayMode = TabViewCloseButtonOverlayMode.Always;
			Assert.True(LayoutHarness.Pump(() => view.CloseElement(1).Peer.Widget.IsMapped), "Always");
			Assert.False(view.CloseElement(2).Peer.Widget.IsMapped, "a tab that is not closable never shows it");

			view.CloseButtonOverlayMode = TabViewCloseButtonOverlayMode.OnPointerOver;
			Assert.True(LayoutHarness.Pump(() => !view.CloseElement(0).Peer.Widget.IsMapped), "OnPointerOver");
		});
	}

	[Fact]
	public void The_add_button_raises_AddTabButtonClick_and_runs_the_command_and_can_be_hidden()
	{
		Run(() =>
		{
			var view = new TabView { AddTabButtonCommandParameter = "p" };
			var log = new List<string>();
			view.AddTabButtonClick += (s, e) => log.Add("click:" + (e == null ? "null" : "x"));
			view.AddTabButtonCommand = new Command(p => log.Add("command:" + p));
			Tap(view.AddButtonElement);
			Assert.Equal(new[] { "click:null", "command:p" }, log);

			using var h = new LayoutHarness(view, 400, 200);
			Assert.True(LayoutHarness.Pump(() => view.AddButtonElement.Peer.Widget.IsMapped));
			view.IsAddTabButtonVisible = false;
			Assert.True(LayoutHarness.Pump(() => !view.AddButtonElement.Peer.Widget.IsMapped));
		});
	}

	sealed class Command : WpfInput.ICommand
	{
		readonly Action<object?> _run;

		public Command(Action<object?> run)
		{
			_run = run;
		}

		public event EventHandler? CanExecuteChanged
		{
			add { }
			remove { }
		}

		public bool CanExecute(object? parameter) => true;

		public void Execute(object? parameter) => _run(parameter);
	}

	[Fact]
	public void Removing_the_selected_tab_selects_the_tab_that_takes_its_place()
	{
		Run(() =>
		{
			var view = new TabView();
			var tabs = new[] { Tab("A"), Tab("B"), Tab("C") };
			foreach (var t in tabs)
				view.TabItems.Add(t);
			view.SelectedIndex = 1;
			var log = new List<string>();
			view.SelectionChanged += (s, e) => log.Add(
				(e.RemovedItems.Count > 0 ? ((TabViewItem)e.RemovedItems[0]).Header : "-") + ">"
				+ (e.AddedItems.Count > 0 ? ((TabViewItem)e.AddedItems[0]).Header : "-"));

			view.TabItems.Remove(tabs[1]);
			Assert.Equal(1, view.SelectedIndex);
			Assert.Same(tabs[2], view.SelectedItem);

			view.TabItems.Remove(tabs[2]);
			Assert.Equal(0, view.SelectedIndex);
			Assert.Same(tabs[0], view.SelectedItem);

			// Removing a tab before the selected one only moves the index.
			view.TabItems.Insert(0, tabs[1]);
			Assert.Equal(1, view.SelectedIndex);
			view.TabItems.Remove(tabs[1]);
			Assert.Equal(0, view.SelectedIndex);
			view.TabItems.Remove(tabs[0]);
			Assert.Equal(-1, view.SelectedIndex);
			Assert.Null(view.SelectedItem);
			Assert.Equal(new[] { "B>C", "C>A", "A>-" }, log);
		});
	}

	[Fact]
	public void A_selection_set_before_the_tabs_exist_is_applied_when_they_arrive()
	{
		Run(() =>
		{
			var view = new TabView { SelectedIndex = 1 };
			var a = Tab("A");
			var b = Tab("B");
			view.TabItems.Add(a);
			Assert.Null(view.SelectedItem);
			Assert.Equal(1, view.SelectedIndex);
			view.TabItems.Add(b);
			Assert.Same(b, view.SelectedItem);
			Assert.Equal(1, view.SelectedIndex);
		});
	}

	[Fact]
	public void A_tab_declared_IsSelected_takes_the_selection()
	{
		Run(() =>
		{
			var view = new TabView();
			var a = Tab("A");
			var b = Tab("B");
			view.TabItems.Add(a);
			view.TabItems.Add(b);
			b.IsSelected = true;
			Assert.Equal(1, view.SelectedIndex);
			Assert.False(a.IsSelected);
		});
	}

	[Fact]
	public void TabItemsSource_follows_a_collection_and_a_template_rooted_in_a_TabViewItem_makes_the_container()
	{
		Run(() =>
		{
			var people = new ObservableCollection<Person>
			{
				new Person { Name = "Ann" }, new Person { Name = "Bob" },
			};
			var template = new DataTemplate();
			template.TreeFactory = _ =>
			{
				var tab = new TabViewItem();
				tab.SetBinding(TabViewItem.HeaderProperty, new Binding { Path = new PropertyPath("Name") });
				var text = new TextBlock();
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
				tab.Content = text;
				return tab;
			};
			var view = new TabView { TabItemTemplate = template, TabItemsSource = people };
			Assert.Equal(2, view.TabItems.Count);
			Assert.Equal("Ann", ((TabViewItem)view.ContainerFromIndex(0)).Header);
			Assert.Equal("Bob", ((TabViewItem)view.ContainerFromItem(people[1])).Header);
			Assert.Same(people[0], view.SelectedItem);
			Assert.Equal(0, view.SelectedIndex);

			people.Add(new Person { Name = "Cy" });
			Assert.Equal(3, view.TabItems.Count);
			Assert.Equal("Cy", ((TabViewItem)view.ContainerFromIndex(2)).Header);

			people.Remove(people[0]);
			Assert.Same(people[0], view.SelectedItem);
			Assert.Equal("Bob", ((TabViewItem)view.ContainerFromIndex(0)).Header);

			// The app closes a tab by removing it from the source.
			TabViewTabCloseRequestedEventArgs? requested = null;
			view.TabCloseRequested += (s, e) => requested = e;
			Tap(view.CloseElement(0));
			Assert.Same(people[0], requested!.Item);
			Assert.Throws<InvalidOperationException>(() => view.TabItems.Add(new TabViewItem()));
		});
	}

	[Fact]
	public void Plain_data_without_a_container_template_is_shown_through_a_TabViewItem()
	{
		Run(() =>
		{
			var view = new TabView { TabItemsSource = new List<string> { "x", "y" } };
			var tab = (TabViewItem)view.ContainerFromIndex(1);
			Assert.Equal("y", tab.Content);
			Assert.Equal("y", tab.DataContext);
			Assert.Equal("x", view.SelectedItem);
		});
	}

	[Fact]
	public void Ctrl_Tab_Ctrl_Shift_Tab_and_Ctrl_F4_work_on_the_selected_tab()
	{
		Run(() =>
		{
			var view = new TabView();
			var a = Tab("A");
			var b = Tab("B");
			var c = Tab("C");
			view.TabItems.Add(a);
			view.TabItems.Add(b);
			view.TabItems.Add(c);
			var closing = new List<string>();
			view.TabCloseRequested += (s, e) => closing.Add((string)e.Tab.Header);
			var ctrl = WpfInput.ModifierKeys.Control;
			view.Peer.RaiseKeyDownForTest(WpfInput.Key.Tab, ctrl);
			Assert.Equal(1, view.SelectedIndex);
			view.Peer.RaiseKeyDownForTest(WpfInput.Key.Tab, ctrl | WpfInput.ModifierKeys.Shift);
			Assert.Equal(0, view.SelectedIndex);
			view.Peer.RaiseKeyDownForTest(WpfInput.Key.Tab, ctrl | WpfInput.ModifierKeys.Shift);
			Assert.Equal(2, view.SelectedIndex);
			view.Peer.RaiseKeyDownForTest(WpfInput.Key.F4, ctrl);
			Assert.Equal(new[] { "C" }, closing);
			view.Peer.RaiseKeyDownForTest(WpfInput.Key.Tab, WpfInput.ModifierKeys.None);
			Assert.Equal(2, view.SelectedIndex);
		});
	}

	[Fact]
	public void The_tab_strip_lays_out_header_footer_tabs_and_the_content_area_below()
	{
		Run(() =>
		{
			var view = new TabView
			{
				TabStripHeader = new Border { Width = 30, Height = 20 }, TabStripFooter = new Border { Width = 40, Height = 20 },
				TabWidthMode = TabViewWidthMode.SizeToContent,
			};
			var body = new Border { Height = 20 };
			view.TabItems.Add(Tab("Alpha", body));
			view.TabItems.Add(Tab("Beta"));
			using var h = new LayoutHarness(view, 500, 220);
			Assert.True(LayoutHarness.Pump(() => body.Peer.Widget.IsMapped && h.Allocation(body).Height > 0));
			var first = h.Allocation(view.TabElement(0));
			var second = h.Allocation(view.TabElement(1));
			Assert.True(second.X >= first.X + first.Width - 1, $"tabs are side by side: {first} {second}");
			Assert.True(first.X >= 30, "the strip header comes first");
			Assert.True(h.Allocation(body).Y >= first.Y + first.Height - 1, "content below the strip");
			Assert.True(h.Allocation(view.AddButtonElement).X >= second.X + second.Width - 1, "add button after the tabs");

			view.TabWidthMode = TabViewWidthMode.Equal;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(view.TabElement(0)).Width >= 99), "Equal: 100 minimum");
		});
	}

	[Fact]
	public void IconSource_shows_an_icon_in_the_tab_and_Compact_hides_the_header_of_unselected_tabs()
	{
		Run(() =>
		{
			var view = new TabView { TabWidthMode = TabViewWidthMode.Compact };
			view.TabItems.Add(new TabViewItem
			{
				Header = "One", IconSource = new SymbolIconSource { Symbol = Symbol.Home }, Content = new Border(),
			});
			view.TabItems.Add(new TabViewItem
			{
				Header = "Two", IconSource = new SymbolIconSource { Symbol = Symbol.Mail }, Content = new Border(),
			});
			using var h = new LayoutHarness(view, 500, 200);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(view.TabElement(0)).Width > 0));
			Assert.True(h.Allocation(view.TabElement(1)).Width < h.Allocation(view.TabElement(0)).Width,
				"the unselected compact tab is narrower");
			view.SelectedIndex = 1;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(view.TabElement(0)).Width
				< h.Allocation(view.TabElement(1)).Width));
		});
	}

	[Fact]
	public void The_selected_tab_content_sees_the_DataContext_of_its_item_and_the_content_template_applies()
	{
		Run(() =>
		{
			var view = new TabView();
			var template = new DataTemplate();
			template.TreeFactory = _ =>
			{
				var text = new TextBlock();
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
				return text;
			};
			var tab = new TabViewItem { Header = "H", ContentTemplate = template, Content = new Person { Name = "Zed" } };
			view.TabItems.Add(tab);
			using var h = new LayoutHarness(view, 300, 150);
			Assert.True(LayoutHarness.Pump(() => view.ContentArea is ContentPresenter p && p.Shown() is TextBlock t
				&& t.Text == "Zed"));
			tab.Content = new Person { Name = "Yan" };
			Assert.True(LayoutHarness.Pump(() => ((ContentPresenter)view.ContentArea).Shown() is TextBlock t
				&& t.Text == "Yan"));
		});
	}

	[Fact]
	public void TabItemsChanged_and_the_stored_drag_properties()
	{
		Run(() =>
		{
			var view = new TabView();
			int changed = 0;
			view.TabItemsChanged += (s, e) => changed++;
			view.TabItems.Add(Tab("A"));
			view.TabItems.RemoveAt(0);
			Assert.Equal(2, changed);
			Assert.True(view.CanReorderTabs);
			Assert.False(view.CanDragTabs);
			view.CanReorderTabs = false;
			Assert.False(view.CanReorderTabs);
			Assert.Equal(TabViewWidthMode.Equal, view.TabWidthMode);
			Assert.Equal(TabViewCloseButtonOverlayMode.Auto, view.CloseButtonOverlayMode);
		});
	}
}
