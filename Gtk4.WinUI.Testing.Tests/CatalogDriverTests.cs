using System;
using System.Linq;
using System.Windows.Automation;
using Gtk4.Wpf.Testing; // the shared exception types
using Gtk4.WinUI.Testing;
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
}
