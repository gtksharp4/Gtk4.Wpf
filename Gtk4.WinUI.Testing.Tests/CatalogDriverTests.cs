using System;
using System.Linq;
using System.Windows.Automation;
using Gtk4.Wpf.Testing; // the shared exception types
using Gtk4.WinUI.Testing;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Testing.Tests;

/// <summary>The driver against a catalog page: locators, patterns and waits over the WinUI automation peers.</summary>
public class CatalogDriverTests : WinUIUiWindowTest<CatalogWindow>
{
	CatalogWindow Page => (CatalogWindow)App.Window;

	[WinUIUiFact]
	public void AutomationId_finds_an_element_by_its_x_Name()
	{
		var button = App.Find(By.AutomationId("OpenDialogButton"));
		Assert.Equal("Open dialog", button.Current.Name);
		Assert.Equal(ControlType.Button, button.Current.ControlType);
		Assert.Equal("Button", button.Current.ClassName);
	}

	[WinUIUiFact]
	public void Name_finds_an_element_by_its_content_text_and_Type_by_its_WinUI_type()
	{
		Assert.Equal("OpenDialogButton", App.Find(By.Name("Open dialog")).Current.AutomationId);
		Assert.Equal("NameBox", App.Find(By.Type<TextBox>()).Current.AutomationId);
		Assert.Equal(3, App.FindAll(By.Type<ListViewItem>()).Length);
		Assert.Equal("AgreeBox", App.Find(By.AllOf(By.Type<CheckBox>(), By.Name("I agree"))).Current.AutomationId);
	}

	[WinUIUiFact]
	public void Find_throws_with_the_tree_when_nothing_matches()
	{
		var ex = Assert.Throws<ElementNotFoundException>(() => App.Find(By.AutomationId("Nope")));
		Assert.Contains("AutomationId == \"Nope\"", ex.Message);
		Assert.Contains("OpenDialogButton", ex.Message);
	}

	[WinUIUiFact]
	public void AutomationProperties_Name_wins_over_the_content_name()
	{
		Assert.Equal("Notifications", App.Find(By.AutomationId("NotifySwitch")).Current.Name);
	}

	[WinUIUiFact]
	public void Click_invokes_a_button()
	{
		var clicks = 0;
		App.Invoke(() => Page.OpenDialog.Click += (s, e) => clicks++);
		App.Find(By.AutomationId("OpenDialogButton")).Click();
		App.WaitUntil(() => clicks == 1, description: "the click");
	}

	[WinUIUiFact]
	public void Check_and_Uncheck_drive_a_check_box_through_the_Toggle_pattern()
	{
		var box = App.Find(By.AutomationId("AgreeBox"));
		box.Check();
		Assert.True(App.Invoke(() => Page.AgreeBox.IsChecked == true));
		Assert.Equal(ToggleState.On, box.AsToggleState());
		box.Uncheck();
		Assert.False(App.Invoke(() => Page.AgreeBox.IsChecked == true));
	}

	[WinUIUiFact]
	public void Toggle_flips_a_toggle_switch()
	{
		var toggle = App.Find(By.AutomationId("NotifySwitch"));
		toggle.Toggle();
		Assert.True(App.Invoke(() => Page.Switch.IsOn));
		toggle.Toggle();
		Assert.False(App.Invoke(() => Page.Switch.IsOn));
	}

	[WinUIUiFact]
	public void SetText_replaces_the_text_of_a_text_box_through_the_Value_pattern()
	{
		var box = App.Find(By.AutomationId("NameBox"));
		box.SetText("Ada");
		Assert.Equal("Ada", App.Invoke(() => Page.NameBox.Text));
		Assert.Equal("Ada", box.GetText());
	}

	[WinUIUiFact]
	public void Select_picks_a_list_item_and_the_page_sees_the_selection()
	{
		App.Find(By.Name("Banana")).Select();
		App.WaitUntil(() => Page.SelectedFruit == "Banana", description: "the selection");
	}

	[WinUIUiFact]
	public void SetValue_moves_a_slider_through_the_RangeValue_pattern()
	{
		var slider = App.Find(By.AutomationId("VolumeSlider"));
		slider.SetValue(42);
		Assert.Equal(42, App.Invoke(() => Page.Volume.Value));
		Assert.Equal(42, slider.GetValue());
	}

	[WinUIUiFact]
	public void Expand_and_Collapse_drive_an_expander()
	{
		var expander = App.Find(By.AutomationId("DetailsExpander"));
		expander.Expand();
		Assert.True(App.Invoke(() => Page.Details.IsExpanded));
		expander.Collapse();
		Assert.False(App.Invoke(() => Page.Details.IsExpanded));
	}

	[WinUIUiFact]
	public void Select_on_a_navigation_item_navigates()
	{
		App.Find(By.AutomationId("ListItem")).Select();
		App.WaitUntil(() => Page.Selected == "items", description: "the navigation");
	}

	[WinUIUiFact]
	public void A_list_peer_lists_its_items_as_children_and_the_selection_as_providers()
	{
		App.Invoke(() =>
		{
			var peer = (ListViewAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(Page.Items);
			var items = peer.GetChildren().OfType<ListViewItemAutomationPeer>().ToList();
			Assert.Equal(new[] { "Apple", "Banana", "Cherry" }, items.Select(i => i.GetName()));
			Assert.Empty(peer.GetSelection());
			Page.Items.SelectedIndex = 2;
			var selected = Assert.Single(peer.GetSelection());
			Assert.Equal("Cherry", FrameworkElementAutomationPeer.FromElement(Page.Items).GetChildren()
				.Single(c => c.GetName() == "Cherry").GetName());
			Assert.False(peer.CanSelectMultiple);
			var pattern = items[2].GetPattern(Microsoft.UI.Xaml.Automation.Peers.PatternInterface.SelectionItem);
			var item = (ISelectionItemProvider)pattern!;
			Assert.True(item.IsSelected);
			Assert.NotNull(item.SelectionContainer);
		});
	}

	[WinUIUiFact]
	public void SetText_on_a_combo_box_picks_the_item_and_Expand_opens_the_drop_down()
	{
		var combo = App.Find(By.AutomationId("SizeCombo"));
		combo.SetText("Medium");
		Assert.Equal(1, App.Invoke(() => Page.Combo.SelectedIndex));
		Assert.Equal("Medium", combo.GetText());
		combo.Expand();
		Assert.True(App.Invoke(() => Page.Combo.IsDropDownOpen));
		combo.Collapse();
		Assert.False(App.Invoke(() => Page.Combo.IsDropDownOpen));
		Assert.Throws<ArgumentException>(() => combo.SetText("Huge"));
	}

	[WinUIUiFact]
	public void Scroll_moves_a_scroll_viewer_through_the_Scroll_pattern()
	{
		App.Invoke(() => Page.Scroller.Height = 120);
		App.WaitUntil(() => App.Invoke(() => Page.Scroller.ScrollableHeight) > 0, description: "overflow");
		var scroller = App.Find(By.AutomationId("PageScroller"));
		var pattern = (ScrollPattern)scroller.GetCurrentPattern(ScrollPattern.Pattern);
		Assert.True(pattern.Current.VerticallyScrollable);
		Assert.Equal(0, pattern.Current.VerticalScrollPercent);
		scroller.Scroll(ScrollAmount.NoAmount, ScrollAmount.LargeIncrement);
		App.WaitUntil(() => App.Invoke(() => Page.Scroller.VerticalOffset) > 0, description: "the scroll");
		scroller.ScrollTo(-1, 100);
		App.WaitUntil(() => pattern.Current.VerticalScrollPercent > 99, description: "the end of the content");
	}

	[WinUIUiFact]
	public void A_disabled_control_refuses_its_patterns()
	{
		App.Invoke(() => Page.Switch.IsEnabled = false);
		Assert.Throws<ElementNotEnabledException>(() => App.Find(By.AutomationId("NotifySwitch")).Toggle());
		Assert.False(App.Invoke(() => Page.Switch.IsOn));
	}

	[WinUIUiFact]
	public void A_content_dialog_opened_by_a_click_is_found_and_answered_through_its_buttons()
	{
		App.Find(By.AutomationId("OpenDialogButton")).Click();
		var delete = App.WaitFor(By.AllOf(By.ControlType(ControlType.Button), By.Name("Delete")));
		Assert.NotNull(App.TryFind(By.Name("Delete file?")));
		delete.Click();
		App.WaitUntil(() => Page.DialogResult == ContentDialogResult.Primary, description: "the dialog result");
		App.WaitForGone(By.Name("Delete file?"));
	}

	[WinUIUiFact]
	public void Routed_mouse_and_keyboard_input_reach_the_WinUI_handlers()
	{
		int taps = 0;
		var keys = new System.Collections.Generic.List<Windows.System.VirtualKey>();
		App.Invoke(() =>
		{
			Page.Status.PointerPressed += (s, e) => taps++;
			Page.NameBox.KeyDown += (s, e) => keys.Add(e.Key);
		});
		App.Input.Mouse.Click(App.Find(By.AutomationId("StatusText")));
		App.WaitUntil(() => taps == 1, description: "the routed pointer press");
		App.Input.Keyboard.Press(System.Windows.Input.Key.A, target: App.Find(By.AutomationId("NameBox")));
		App.WaitUntil(() => keys.Contains(Windows.System.VirtualKey.A), description: "the key down");
	}

	[WinUIUiFact]
	public void WaitUntil_times_out_with_the_tree_and_WaitFor_returns_a_late_element()
	{
		var ex = Assert.Throws<WaitTimeoutException>(
			() => App.WaitUntil(() => false, TimeSpan.FromMilliseconds(200), "never"));
		Assert.Contains("never", ex.Message);
		Assert.Contains("OpenDialogButton", ex.Message);
		App.Invoke(() => Page.Status.Text = "Done");
		Assert.Equal("StatusText", App.WaitFor(By.Name("Done")).Current.AutomationId);
	}

	[WinUIUiFact]
	public void Screenshot_renders_the_window_and_SaveEvidence_writes_the_tree_and_a_PNG()
	{
		byte[] png = App.Screenshot();
		Assert.True(png.Length > 100);
		Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png.Take(4).ToArray());
		Assert.True(App.Screenshot(App.Find(By.AutomationId("OpenDialogButton"))).Length > 100);

		string previous = WinUIAppHost.EvidenceDirectory;
		string dir = System.IO.Path.Combine(
			System.IO.Path.GetTempPath(), "winui-evidence-" + Guid.NewGuid().ToString("N"));
		WinUIAppHost.EvidenceDirectory = dir;
		try
		{
			string[] files = App.SaveEvidence("catalog");
			Assert.Equal(2, files.Length);
			Assert.Contains("OpenDialogButton", System.IO.File.ReadAllText(files[0]));
			Assert.Equal(0x89, System.IO.File.ReadAllBytes(files[1])[0]);
		}
		finally
		{
			WinUIAppHost.EvidenceDirectory = previous;
			if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
		}
	}

	[WinUIUiFact]
	public void Selecting_an_item_raises_the_SelectionItem_event_for_a_listening_client()
	{
		var selected = new System.Collections.Generic.List<string>();
		Automation.AddAutomationEventHandler(SelectionItemPattern.ElementSelectedEvent, App.MainWindow,
			TreeScope.Subtree, (s, e) => selected.Add(((AutomationElement)s).Current.Name));
		App.Find(By.Name("Cherry")).Select();
		App.WaitUntil(() => selected.Contains("Cherry"), description: "the selection event");
	}

	[WinUIUiFact]
	public void A_built_in_peer_in_the_tree_keeps_the_engine_role_and_raises_ToggleState_changes()
	{
		var box = App.Find(By.AutomationId("AgreeBox"));
		var changes = new System.Collections.Generic.List<AutomationPropertyChangedEventArgs>();
		Automation.AddAutomationPropertyChangedEventHandler(box, TreeScope.Element, (s, e) => changes.Add(e),
			TogglePattern.ToggleStateProperty);
		App.Invoke(() => Page.AgreeBox.IsChecked = true);
		App.WaitUntil(() => changes.Count > 0, description: "the ToggleState change");
		Assert.Equal(ToggleState.On, changes[0].NewValue);
		Assert.Equal(Gtk.AccessibleRole.Checkbox, App.Invoke(() => Page.AgreeBox.Peer.Widget.AccessibleRole));
	}
}
