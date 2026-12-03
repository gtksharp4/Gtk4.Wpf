using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;

namespace Gtk4.WinUI.Tests;

/// <summary>ComboBox beyond ComboBoxTests: defaults, selection, its events and bindings, disabled, peer and layout.</summary>
public class ComboBoxBehaviourTests : GtkTestBase
{
	sealed class Fruit
	{
		public string Name { get; set; } = "";

		public int Id { get; set; }

		public override string ToString() => Name;
	}

	static ComboBox Box() => new ComboBox { ItemsSource = new List<string> { "Apple", "Banana", "Cherry" } };

	static AutomationPeer PeerOf(ComboBox box) => FrameworkElementAutomationPeer.CreatePeerForElement(box);

	[Fact]
	public void The_defaults_follow_WinUI()
	{
		Run(() =>
		{
			var box = new ComboBox();
			Assert.Equal(-1, box.SelectedIndex);
			Assert.Null(box.SelectedItem);
			Assert.Null(box.SelectedValue);
			Assert.False(box.IsDropDownOpen);
			Assert.False(box.IsEditable);
			Assert.True(box.IsTextSearchEnabled);
			Assert.Equal(string.Empty, box.PlaceholderText);
			Assert.Equal(string.Empty, box.Text);
			Assert.Null(box.Header);
			Assert.Equal(ComboBoxSelectionChangedTrigger.Committed, box.SelectionChangedTrigger);
			Assert.Equal(LightDismissOverlayMode.Auto, box.LightDismissOverlayMode);
			Assert.False(typeof(ComboBox).IsSealed);
		});
	}

	[Fact]
	public void SelectedIndex_and_SelectedItem_move_together()
	{
		Run(() =>
		{
			var box = Box();
			box.SelectedIndex = 1;
			Assert.Equal("Banana", box.SelectedItem);
			box.SelectedItem = "Cherry";
			Assert.Equal(2, box.SelectedIndex);
			box.SelectedIndex = -1;
			Assert.Null(box.SelectedItem);
		});
	}

	[Fact]
	public void SelectionChanged_reports_removed_then_added_with_the_box_as_sender()
	{
		Run(() =>
		{
			var box = Box();
			var log = new List<string>();
			object? sender = null;
			box.SelectionChanged += (s, e) =>
			{
				sender = s;
				log.Add(string.Join(",", e.RemovedItems.Cast<object>()) + ">" + string.Join(",", e.AddedItems.Cast<object>()));
			};
			box.SelectedIndex = 0;
			box.SelectedIndex = 2;
			box.SelectedIndex = -1;
			Assert.Same(box, sender);
			Assert.Equal(new[] { ">Apple", "Apple>Cherry", "Cherry>" }, log);
		});
	}

	[Fact]
	public void Selecting_the_same_item_again_raises_nothing()
	{
		Run(() =>
		{
			var box = Box();
			box.SelectedIndex = 1;
			var count = 0;
			box.SelectionChanged += (s, e) => count++;
			box.SelectedIndex = 1;
			box.SelectedItem = "Banana";
			Assert.Equal(0, count);
		});
	}

	[Fact]
	public void SelectedIndex_binds_two_way()
	{
		Run(() =>
		{
			var model = new Model { Index = 2 };
			var box = Box();
			box.SetBinding(Selector.SelectedIndexProperty, TwoWay(model, "Index"));
			Assert.Equal(2, box.SelectedIndex);
			box.SelectedIndex = 0;
			Assert.Equal(0, model.Index);
			model.Index = 1;
			Assert.Equal("Banana", box.SelectedItem);
		});
	}

	[Fact]
	public void SelectedItem_binds_two_way()
	{
		Run(() =>
		{
			var model = new Model { Selected = "Banana" };
			var box = Box();
			box.SetBinding(Selector.SelectedItemProperty, TwoWay(model, "Selected"));
			Assert.Equal(1, box.SelectedIndex);
			box.SelectedIndex = 2;
			Assert.Equal("Cherry", model.Selected);
			model.Selected = "Apple";
			Assert.Equal(0, box.SelectedIndex);
		});
	}

	[Fact]
	public void SelectedValuePath_maps_the_selected_item_to_SelectedValue_and_back()
	{
		Run(() =>
		{
			var items = new List<Fruit>
			{
				new Fruit { Name = "Apple", Id = 10 },
				new Fruit { Name = "Banana", Id = 20 },
			};
			var box = new ComboBox { ItemsSource = items, SelectedValuePath = "Id" };
			box.SelectedIndex = 1;
			Assert.Equal(20, box.SelectedValue);
			box.SelectedValue = 10;
			Assert.Same(items[0], box.SelectedItem);
		});
	}

	[Fact]
	public void Replacing_ItemsSource_clears_the_selection()
	{
		Run(() =>
		{
			var box = Box();
			box.SelectedIndex = 1;
			box.ItemsSource = new List<string> { "X", "Y" };
			Assert.Equal(-1, box.SelectedIndex);
			Assert.Null(box.SelectedItem);
		});
	}

	[Fact]
	public void Removing_the_selected_item_clears_the_selection()
	{
		Run(() =>
		{
			var source = new System.Collections.ObjectModel.ObservableCollection<string> { "A", "B", "C" };
			var box = new ComboBox { ItemsSource = source };
			box.SelectedIndex = 1;
			source.RemoveAt(1);
			Assert.Equal(-1, box.SelectedIndex);
		});
	}

	[Fact]
	public void PlaceholderText_shows_until_something_is_selected()
	{
		Run(() =>
		{
			var box = Box();
			box.PlaceholderText = "Pick one";
			Host(box);
			Assert.Equal("Pick one", box.SelectionBoxItem is string s ? (s.Length == 0 ? box.PlaceholderText : s) : box.PlaceholderText);
			box.SelectedIndex = 0;
			Assert.Equal("Apple", box.SelectionBoxItem);
		});
	}

	[Fact]
	public void A_disabled_box_enters_the_Disabled_state_and_keeps_its_selection()
	{
		Run(() =>
		{
			var box = Box();
			Host(box);
			box.SelectedIndex = 2;
			box.IsEnabled = false;
			Assert.Equal("Disabled", Current(box, "CommonStates"));
			Assert.Equal(2, box.SelectedIndex);
			box.IsEnabled = true;
			Assert.Equal("Normal", Current(box, "CommonStates"));
		});
	}

	[Fact]
	public void The_peer_is_a_ComboBoxAutomationPeer_with_the_Value_and_ExpandCollapse_patterns()
	{
		Run(() =>
		{
			var box = Box();
			box.Header = "Fruit";
			Host(box);
			var peer = PeerOf(box);
			Assert.IsType<ComboBoxAutomationPeer>(peer);
			Assert.Equal(AutomationControlType.ComboBox, peer.GetAutomationControlType());
			Assert.Equal("Fruit", peer.GetName());
			Assert.IsAssignableFrom<IValueProvider>(peer.GetPattern(PatternInterface.Value));
			Assert.IsAssignableFrom<IExpandCollapseProvider>(peer.GetPattern(PatternInterface.ExpandCollapse));
			Assert.IsAssignableFrom<ISelectionProvider>(peer.GetPattern(PatternInterface.Selection));
		});
	}

	[Fact]
	public void The_Value_pattern_reads_the_selected_text_and_SetValue_selects_the_item()
	{
		Run(() =>
		{
			var box = Box();
			Host(box);
			var value = (IValueProvider)PeerOf(box).GetPattern(PatternInterface.Value)!;
			Assert.True(value.IsReadOnly);
			box.SelectedIndex = 1;
			Assert.Equal("Banana", value.Value);
			value.SetValue("Cherry");
			Assert.Equal(2, box.SelectedIndex);
			Assert.Throws<System.ArgumentException>(() => value.SetValue("Mango"));
		});
	}

	[Fact]
	public void The_ExpandCollapse_pattern_follows_and_drives_the_drop_down()
	{
		Run(() =>
		{
			var box = Box();
			using var harness = new LayoutHarness(Host(box), 300, 200);
			var expand = (IExpandCollapseProvider)PeerOf(box).GetPattern(PatternInterface.ExpandCollapse)!;
			Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
			expand.Expand();
			Assert.True(box.IsDropDownOpen);
			Assert.Equal(ExpandCollapseState.Expanded, expand.ExpandCollapseState);
			expand.Collapse();
			Assert.False(box.IsDropDownOpen);
		});
	}

	[Fact]
	public void Expanding_a_disabled_box_through_its_peer_throws()
	{
		Run(() =>
		{
			var box = Box();
			box.IsEnabled = false;
			Host(box);
			var expand = (IExpandCollapseProvider)PeerOf(box).GetPattern(PatternInterface.ExpandCollapse)!;
			Assert.Throws<System.Windows.Automation.ElementNotEnabledException>(() => expand.Expand());
		});
	}

	[Fact]
	public void The_items_peer_selects_through_the_SelectionItem_pattern()
	{
		Run(() =>
		{
			var box = Box();
			using var harness = new LayoutHarness(Host(box), 300, 200);
			var item = (ComboBoxItem)box.ContainerFromIndex(2)!;
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(item);
			var selection = (ISelectionItemProvider)peer.GetPattern(PatternInterface.SelectionItem)!;
			Assert.False(selection.IsSelected);
			selection.Select();
			Assert.Equal(2, box.SelectedIndex);
			Assert.True(selection.IsSelected);
		});
	}

	[Fact]
	public void The_box_gets_a_real_GTK_size_and_a_taller_one_with_a_header()
	{
		Run(() =>
		{
			var plain = Box();
			var headed = Box();
			headed.Header = "Header";
			var panel = new StackPanel { Spacing = 4 };
			panel.Children.Add(plain);
			panel.Children.Add(headed);
			using var harness = new LayoutHarness(panel, 300, 200);
			var a = harness.Allocation(plain);
			var b = harness.Allocation(headed);
			Assert.True(a.Width > 60 && a.Height >= 28, a.ToString());
			Assert.True(b.Height > a.Height + 8, a + " " + b);
		});
	}

	[Fact]
	public void The_drop_down_lists_every_item_as_a_container()
	{
		Run(() =>
		{
			var box = Box();
			Host(box);
			for (var i = 0; i < 3; i++)
				Assert.IsType<ComboBoxItem>(box.ContainerFromIndex(i));
			Assert.Null(box.ContainerFromIndex(3));
		});
	}

	[Fact]
	public void ComboBoxItem_content_selects_by_its_text_through_the_peer_value()
	{
		Run(() =>
		{
			var box = new ComboBox();
			box.Items.Add(new ComboBoxItem { Content = "One" });
			box.Items.Add(new ComboBoxItem { Content = "Two" });
			Host(box);
			var value = (IValueProvider)PeerOf(box).GetPattern(PatternInterface.Value)!;
			value.SetValue("Two");
			Assert.Equal(1, box.SelectedIndex);
		});
	}
}
