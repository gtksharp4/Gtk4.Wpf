using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>FlipView, SemanticZoom, ListViewPersistenceHelper, IKeyIndexMapping and the stored members of this round.</summary>
public class ItemsCoverage3Tests : GtkTestBase
{
	static IEnumerable<T> Descendants<T>(DependencyObject node) where T : DependencyObject
	{
		if (node is T match)
			yield return match;
		if (node is UIElement element)
			foreach (var child in element.LogicalChildren)
				foreach (var found in Descendants<T>(child))
					yield return found;
	}

	static void Click(Button button) => ((System.Windows.Controls.Button)button.Peer).AutomationClick();

	static DataTemplate Label() => new DataTemplate
	{
		TreeFactory = _ =>
		{
			var text = new TextBlock();
			text.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding());
			return text;
		},
	};

	static FlipView Flip(params string[] items)
	{
		var flip = new FlipView();
		foreach (var item in items)
			flip.Items.Add(item);
		return flip;
	}

	static List<Button> Buttons(FlipView flip) => Descendants<Button>(flip).ToList();

	[Fact]
	public void FlipView_selects_the_first_item_and_shows_only_that_page()
	{
		Run(() =>
		{
			var flip = Flip("a", "b", "c");
			Assert.IsType<FlipViewItem>(flip.ContainerFromIndex(0));
			Assert.Equal(0, flip.SelectedIndex);
			Assert.Equal("a", flip.SelectedItem);
			Assert.Equal(Visibility.Visible, ((UIElement)flip.ContainerFromIndex(0)).Visibility);
			Assert.Equal(Visibility.Collapsed, ((UIElement)flip.ContainerFromIndex(1)).Visibility);
			Assert.Equal(Visibility.Collapsed, ((UIElement)flip.ContainerFromIndex(2)).Visibility);

			flip.SelectedIndex = 2;
			Assert.Equal(Visibility.Collapsed, ((UIElement)flip.ContainerFromIndex(0)).Visibility);
			Assert.Equal(Visibility.Visible, ((UIElement)flip.ContainerFromIndex(2)).Visibility);
			flip.SelectedItem = "b";
			Assert.Equal(1, flip.SelectedIndex);
			Assert.Equal(Visibility.Visible, ((UIElement)flip.ContainerFromIndex(1)).Visibility);
			Assert.Equal(Visibility.Collapsed, ((UIElement)flip.ContainerFromIndex(2)).Visibility);
		});
	}

	[Fact]
	public void FlipView_has_no_selection_without_items_and_selects_when_items_arrive()
	{
		Run(() =>
		{
			var flip = new FlipView();
			Assert.Equal(-1, flip.SelectedIndex);
			var events = new List<SelectionChangedEventArgs>();
			flip.SelectionChanged += (s, e) => events.Add(e);
			flip.ItemsSource = new List<string> { "x", "y" };
			Assert.Equal(0, flip.SelectedIndex);
			Assert.Equal("x", flip.SelectedItem);
			Assert.Contains(events, e => e.AddedItems.Contains("x"));
		});
	}

	[Fact]
	public void FlipView_applies_the_item_template_to_the_pages()
	{
		Run(() =>
		{
			var flip = new FlipView { ItemTemplate = Label(), ItemsSource = new[] { "one", "two" } };
			var pages = flip.Items.Select((_, i) => (FlipViewItem)flip.ContainerFromIndex(i)).ToList();
			Assert.Equal("one", Descendants<TextBlock>(pages[0]).First().Text);
			Assert.Equal("two", Descendants<TextBlock>(pages[1]).First().Text);
		});
	}

	[Fact]
	public void FlipView_buttons_step_through_the_items_and_hide_at_the_ends()
	{
		Run(() =>
		{
			var flip = Flip("a", "b", "c");
			var buttons = Buttons(flip);
			var previous = buttons[0];
			var next = buttons[1];
			Assert.Equal(Visibility.Collapsed, previous.Visibility);
			Assert.Equal(Visibility.Visible, next.Visibility);
			Click(next);
			Assert.Equal(1, flip.SelectedIndex);
			Assert.Equal(Visibility.Visible, previous.Visibility);
			Assert.Equal(Visibility.Visible, next.Visibility);
			Click(next);
			Assert.Equal(2, flip.SelectedIndex);
			Assert.Equal(Visibility.Collapsed, next.Visibility);
			Click(previous);
			Click(previous);
			Assert.Equal(0, flip.SelectedIndex);
			Assert.Equal(Visibility.Collapsed, previous.Visibility);
		});
	}

	[Fact]
	public void FlipView_selects_the_neighbour_when_the_selected_item_is_removed_and_never_deselects_by_removal()
	{
		Run(() =>
		{
			var items = new ObservableCollection<string> { "a", "b", "c" };
			var flip = new FlipView { ItemsSource = items };
			flip.SelectedIndex = 1;
			items.RemoveAt(1);
			Assert.Equal(1, flip.SelectedIndex);
			Assert.Equal("c", flip.SelectedItem);
			Assert.Equal(Visibility.Visible, ((UIElement)flip.ContainerFromIndex(1)).Visibility);
			items.RemoveAt(1);
			Assert.Equal(0, flip.SelectedIndex);
			Assert.Equal("a", flip.SelectedItem);
			items.Clear();
			Assert.Equal(-1, flip.SelectedIndex);
			items.Add("z");
			Assert.Equal(0, flip.SelectedIndex);
		});
	}

	[Fact]
	public void FlipView_page_is_laid_out_over_the_whole_control_and_the_hidden_pages_take_no_room()
	{
		Run(() =>
		{
			var flip = new FlipView { ItemTemplate = Label(), ItemsSource = new[] { "one", "two" } };
			using var harness = new LayoutHarness(flip, 200, 100);
			var first = (FlipViewItem)flip.ContainerFromIndex(0);
			var second = (FlipViewItem)flip.ContainerFromIndex(1);
			var shown = harness.Allocation(first);
			Assert.Equal(200, shown.Width, 1);
			Assert.Equal(100, shown.Height, 1);
			flip.SelectedIndex = 1;
			Assert.True(LayoutHarness.Pump(() => harness.Allocation(second).Width > 100));
			Assert.Equal(200, harness.Allocation(second).Width, 1);
			Assert.False(first.Peer.Widget.IsMapped);
		});
	}

	[Fact]
	public void FlipView_UseTouchAnimationsForAllNavigation_is_stored_and_a_vertical_panel_puts_the_buttons_at_the_ends()
	{
		Run(() =>
		{
			var flip = Flip("a", "b");
			Assert.True(flip.UseTouchAnimationsForAllNavigation);
			flip.UseTouchAnimationsForAllNavigation = false;
			Assert.False(flip.UseTouchAnimationsForAllNavigation);
			Assert.Equal(HorizontalAlignment.Right, Buttons(flip)[1].HorizontalAlignment);
			flip.ItemsPanel = new ItemsPanelTemplate { TreeFactory = _ => new StackPanel { Orientation = Orientation.Vertical } };
			Assert.True(Pump(() => Buttons(flip)[1].VerticalAlignment == VerticalAlignment.Bottom));
			Assert.Equal(HorizontalAlignment.Center, Buttons(flip)[1].HorizontalAlignment);
		});
	}

	sealed class Views
	{
		public ListView In = new ListView();
		public ListView Out = new ListView();
		public SemanticZoom Zoom = new SemanticZoom();

		public Views()
		{
			In.ItemsSource = Enumerable.Range(0, 30).Select(i => "item" + i).ToList();
			Out.ItemsSource = new[] { "A", "B", "C" };
			Zoom.ZoomedInView = In;
			Zoom.ZoomedOutView = Out;
		}
	}

	[Fact]
	public void SemanticZoom_shows_the_active_view_and_toggles()
	{
		Run(() =>
		{
			var v = new Views();
			Assert.True(v.Zoom.IsZoomedInViewActive);
			Assert.Equal(Visibility.Visible, v.In.Visibility);
			Assert.Equal(Visibility.Collapsed, v.Out.Visibility);
			Assert.Same(v.Zoom, v.In.SemanticZoomOwner);
			Assert.Same(v.Zoom, v.Out.SemanticZoomOwner);
			Assert.True(v.In.IsZoomedInView);
			Assert.False(v.Out.IsZoomedInView);
			Assert.True(v.In.IsActiveView);
			Assert.False(v.Out.IsActiveView);

			v.Zoom.ToggleActiveView();
			Assert.False(v.Zoom.IsZoomedInViewActive);
			Assert.Equal(Visibility.Collapsed, v.In.Visibility);
			Assert.Equal(Visibility.Visible, v.Out.Visibility);
			Assert.True(v.Out.IsActiveView);
			Assert.False(v.In.IsActiveView);

			v.Zoom.IsZoomedInViewActive = true;
			Assert.Equal(Visibility.Visible, v.In.Visibility);
			Assert.Equal(Visibility.Collapsed, v.Out.Visibility);
		});
	}

	[Fact]
	public void SemanticZoom_CanChangeViews_false_blocks_the_toggle()
	{
		Run(() =>
		{
			var v = new Views();
			v.Zoom.CanChangeViews = false;
			v.Zoom.ToggleActiveView();
			Assert.True(v.Zoom.IsZoomedInViewActive);
			v.Zoom.CanChangeViews = true;
			v.Zoom.ToggleActiveView();
			Assert.False(v.Zoom.IsZoomedInViewActive);
		});
	}

	[Fact]
	public void SemanticZoom_raises_the_change_events_with_the_locations_and_lets_the_handler_choose_the_destination()
	{
		Run(() =>
		{
			var v = new Views();
			var log = new List<string>();
			v.In.SelectedIndex = 7;
			v.Zoom.ViewChangeStarted += (s, e) =>
			{
				log.Add($"started in={e.IsSourceZoomedInView} src={e.SourceItem.Item} active={v.Zoom.IsZoomedInViewActive}");
				if (e.IsSourceZoomedInView)
					e.DestinationItem.Item = "B";
				else
					e.DestinationItem.Item = "item" + (e.SourceItem.Item?.ToString() == "C" ? 20 : 0);
			};
			v.Zoom.ViewChangeCompleted += (s, e) =>
				log.Add($"completed in={e.IsSourceZoomedInView} dst={e.DestinationItem.Item} active={v.Zoom.IsZoomedInViewActive}");

			v.Zoom.ToggleActiveView();
			Assert.Equal(new[]
			{
				"started in=True src=item7 active=False",
				"completed in=True dst=B active=False",
			}, log);

			log.Clear();
			v.Zoom.ToggleActiveView();
			Assert.Equal("started in=False src= active=True", log[0]);
		});
	}

	[Fact]
	public void SemanticZoom_calls_the_view_methods_in_order()
	{
		Run(() =>
		{
			var calls = new List<string>();
			var zoomedIn = new RecordingView("in", calls);
			var zoomedOut = new RecordingView("out", calls);
			var zoom = new SemanticZoom { ZoomedInView = zoomedIn, ZoomedOutView = zoomedOut };
			zoom.ViewChangeStarted += (s, e) => calls.Add("event started");
			zoom.ViewChangeCompleted += (s, e) => calls.Add("event completed");
			zoom.ToggleActiveView();
			Assert.Equal(new[]
			{
				"in init", "out init", "in startFrom", "event started", "out startTo", "in completeFrom", "out completeTo",
				"out makeVisible", "in complete", "out complete", "event completed",
			}, calls);
			Assert.True(zoomedOut.IsActiveView);
			Assert.False(zoomedIn.IsActiveView);
			Assert.Same(zoom, zoomedIn.SemanticZoomOwner);
		});
	}

	sealed class RecordingView : UserControl, ISemanticZoomInformation
	{
		readonly string _name;
		readonly List<string> _calls;

		public RecordingView(string name, List<string> calls)
		{
			_name = name;
			_calls = calls;
		}

		public bool IsActiveView { get; set; }

		public bool IsZoomedInView { get; set; }

		public SemanticZoom SemanticZoomOwner { get; set; } = null!;

		public void InitializeViewChange() => _calls.Add(_name + " init");

		public void CompleteViewChange() => _calls.Add(_name + " complete");

		public void MakeVisible(SemanticZoomLocation item) => _calls.Add(_name + " makeVisible");

		public void StartViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination) =>
			_calls.Add(_name + " startFrom");

		public void StartViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination) =>
			_calls.Add(_name + " startTo");

		public void CompleteViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination) =>
			_calls.Add(_name + " completeFrom");

		public void CompleteViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination) =>
			_calls.Add(_name + " completeTo");
	}

	[Fact]
	public void SemanticZoom_a_tap_on_a_zoomed_out_item_zooms_in_from_it_and_scrolls_the_destination_into_view()
	{
		Run(() =>
		{
			var v = new Views();
			v.Out.SelectionMode = ListViewSelectionMode.Single;
			object? source = null;
			v.Zoom.ViewChangeStarted += (s, e) =>
			{
				source = e.SourceItem.Item;
				if (!e.IsSourceZoomedInView)
					e.DestinationItem.Item = "item20";
			};
			using var harness = new LayoutHarness(v.Zoom, 300, 200);
			v.Zoom.ToggleActiveView();
			Assert.True(LayoutHarness.Pump(() => v.Out.Peer.Widget.IsMapped));
			Assert.False(v.Zoom.IsZoomedInViewActive);

			v.Out.HandleContainerTap(v.Out.ContainerFromIndex(2), false, false);
			Assert.Equal("C", source);
			Assert.True(v.Zoom.IsZoomedInViewActive);
			Assert.Equal(-1, v.Out.SelectedIndex);
			var target = (UIElement)v.In.ContainerFromItem("item20");
			Assert.True(LayoutHarness.Pump(() =>
				v.In.Peer.Widget.IsMapped && target.Peer.Widget.ComputeBounds(v.In.Peer.Widget, out var b) && b.Y < 40 && b.Y > -1));
		});
	}

	[Fact]
	public void SemanticZoom_zoom_out_button_follows_the_state_and_zooms_out()
	{
		Run(() =>
		{
			var v = new Views();
			var button = Descendants<Button>(v.Zoom).First();
			Assert.Equal(Visibility.Visible, button.Visibility);
			Click(button);
			Assert.False(v.Zoom.IsZoomedInViewActive);
			Assert.Equal(Visibility.Collapsed, button.Visibility);
			v.Zoom.IsZoomedInViewActive = true;
			v.Zoom.IsZoomOutButtonEnabled = false;
			Assert.Equal(Visibility.Collapsed, button.Visibility);
		});
	}

	[Fact]
	public void SemanticZoom_replacing_a_view_detaches_the_old_one()
	{
		Run(() =>
		{
			var v = new Views();
			var other = new GridView();
			v.Zoom.ZoomedOutView = other;
			Assert.Null(v.Out.SemanticZoomOwner);
			Assert.Same(v.Zoom, other.SemanticZoomOwner);
			Assert.False(other.IsZoomedInView);
			Assert.False(Descendants<ListView>(v.Zoom).Contains(v.Out));
			Assert.Throws<ArgumentException>(() => v.Zoom.ZoomedInView = new RecordingNonElement());
		});
	}

	sealed class RecordingNonElement : ISemanticZoomInformation
	{
		public bool IsActiveView { get; set; }

		public bool IsZoomedInView { get; set; }

		public SemanticZoom SemanticZoomOwner { get; set; } = null!;

		public void InitializeViewChange() { }

		public void CompleteViewChange() { }

		public void MakeVisible(SemanticZoomLocation item) { }

		public void StartViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination) { }

		public void StartViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination) { }

		public void CompleteViewChangeFrom(SemanticZoomLocation source, SemanticZoomLocation destination) { }

		public void CompleteViewChangeTo(SemanticZoomLocation source, SemanticZoomLocation destination) { }
	}

	[Fact]
	public void ItemsStackPanel_sticky_headers_and_TreeView_transitions_are_stored()
	{
		Run(() =>
		{
			var panel = new ItemsStackPanel();
			Assert.True(panel.AreStickyGroupHeadersEnabled);
			panel.AreStickyGroupHeadersEnabled = false;
			Assert.False(panel.AreStickyGroupHeadersEnabled);
			var tree = new TreeView();
			Assert.Null(tree.ItemContainerTransitions);
			var transitions = new TransitionCollection { new RepositionThemeTransition() };
			tree.ItemContainerTransitions = transitions;
			Assert.Same(transitions, tree.ItemContainerTransitions);
		});
	}

	sealed class KeyedList : List<string>, IKeyIndexMapping
	{
		public string KeyFromIndex(int index) => "k" + this[index];

		public int IndexFromKey(string key) => IndexOf(key.Substring(1));
	}

	[Fact]
	public void ItemsRepeater_with_a_keyed_source_exposes_the_key_mapping()
	{
		Run(() =>
		{
			var repeater = new ItemsRepeater { ItemsSource = new KeyedList { "a", "b", "c" } };
			var view = repeater.ItemsSourceView;
			Assert.True(view.HasKeyIndexMapping);
			Assert.Equal("kb", view.KeyFromIndex(1));
			Assert.Equal(2, view.IndexFromKey("kc"));

			var plain = new ItemsRepeater { ItemsSource = new List<string> { "a" } };
			Assert.False(plain.ItemsSourceView.HasKeyIndexMapping);
			Assert.Throws<NotSupportedException>(() => plain.ItemsSourceView.KeyFromIndex(0));
			Assert.Throws<NotSupportedException>(() => plain.ItemsSourceView.IndexFromKey("k"));
		});
	}

	static ListView Rows(int count)
	{
		var list = new ListView { ItemsSource = Enumerable.Range(0, count).Select(i => "row" + i).ToList() };
		return list;
	}


	[Fact]
	public void ListViewPersistenceHelper_saves_the_first_visible_item_and_restores_the_scroll_position()
	{
		Run(() =>
		{
			var list = Rows(60);
			using var harness = new LayoutHarness(list, 200, 200);
			var scroll = (System.Windows.Controls.ScrollViewer)list.Peer;
			Assert.True(LayoutHarness.Pump(() => scroll.ScrollableHeight > 200));
			Assert.True(list.TryGetContainerBounds(0, out var first));
			double row = first.Height;
			scroll.ScrollToVerticalOffset(row * 3 + 7);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(scroll.VerticalOffset - (row * 3 + 7)) < 0.5));

			string position = ListViewPersistenceHelper.GetRelativeScrollPosition(list, item => (string)item);
			Assert.NotNull(position);
			Assert.EndsWith(";row3", position);
			Assert.StartsWith("7;", position);

			scroll.ScrollToVerticalOffset(0);
			Assert.True(LayoutHarness.Pump(() => scroll.VerticalOffset < 0.5));
			var source = (IList)list.ItemsSource;
			var action = ListViewPersistenceHelper.SetRelativeScrollPositionAsync(
				list, position, key => Task.FromResult(source[int.Parse(key.Substring(3))]!).AsAsyncOperation());
			var task = action.AsTask();
			Assert.True(LayoutHarness.Pump(() => task.IsCompleted));
			Assert.True(LayoutHarness.Pump(() => Math.Abs(scroll.VerticalOffset - (row * 3 + 7)) < 0.5));
		});
	}

	[Fact]
	public void ListViewPersistenceHelper_edge_cases()
	{
		Run(() =>
		{
			var list = new ListView();
			Assert.Null(ListViewPersistenceHelper.GetRelativeScrollPosition(list, item => "k"));
			Assert.Throws<ArgumentNullException>(() => ListViewPersistenceHelper.GetRelativeScrollPosition(null!, item => "k"));
			Assert.Throws<ArgumentNullException>(() => ListViewPersistenceHelper.GetRelativeScrollPosition(list, null!));
			Assert.Throws<ArgumentNullException>(() =>
				ListViewPersistenceHelper.SetRelativeScrollPositionAsync(list, "0;0;k", null!));
			var calls = 0;
			var action = ListViewPersistenceHelper.SetRelativeScrollPositionAsync(
				list, "garbage", key =>
				{
					calls++;
					return Task.FromResult<object>(null!).AsAsyncOperation();
				});
			Assert.True(action.AsTask().IsCompleted);
			Assert.Equal(0, calls);
		});
	}
}
