using System.Linq;
using System.Windows.Automation;
using Gtk4.Wpf.Testing;
using Gtk4.WinUI.Testing;
using Xunit;

namespace Gtk4.WinUI.Testing.Tests;

/// <summary>The driver against controls with a stock peer of their own: control types, names and patterns.</summary>
public class ControlPeerDriverTests : WinUIUiWindowTest<PeerCatalogWindow>
{
	PeerCatalogWindow Page => (PeerCatalogWindow)App.Window;

	[WinUIUiFact]
	public void An_AppBarToggleButton_is_found_by_its_label_and_toggled()
	{
		var bold = App.Find(By.Name("Bold"));
		Assert.Equal("BoldToggle", bold.Current.AutomationId);
		Assert.Equal(ControlType.Button, bold.Current.ControlType);
		Assert.Equal("AppBarToggleButton", bold.Current.ClassName);
		bold.Check();
		Assert.True(App.Invoke(() => Page.Bold.IsChecked == true));
		Assert.Equal(ToggleState.On, bold.AsToggleState());
	}

	[WinUIUiFact]
	public void A_ToggleSplitButton_reports_and_flips_its_state()
	{
		var mute = App.Find(By.AutomationId("MuteSplit"));
		Assert.Equal("ToggleSplitButton", mute.Current.ClassName);
		Assert.Equal(ToggleState.Off, mute.AsToggleState());
		mute.Toggle();
		App.WaitUntil(() => App.Invoke(() => Page.Mute.IsChecked), description: "the toggle");
		Assert.Equal(ToggleState.On, mute.AsToggleState());
	}

	[WinUIUiFact]
	public void A_SplitButton_is_invoked_through_its_primary_part()
	{
		int clicks = 0;
		App.Invoke(() => Page.Save.Click += (s, e) => clicks++);
		var save = App.Find(By.AutomationId("SaveSplit"));
		Assert.Equal("SplitButton", save.Current.ClassName);
		save.Invoke();
		App.WaitUntil(() => clicks == 1, description: "the click");
	}

	[WinUIUiFact]
	public void An_InfoBar_is_a_status_bar_named_by_its_title()
	{
		var banner = App.Find(By.Name("Heads up"));
		Assert.Equal("Banner", banner.Current.AutomationId);
		Assert.Equal(ControlType.StatusBar, banner.Current.ControlType);
		Assert.Equal("InfoBar", banner.Current.ClassName);
	}

	[WinUIUiFact]
	public void A_ListBox_item_is_selected_through_the_SelectionItem_pattern()
	{
		var list = App.Find(By.AutomationId("FruitBox"));
		Assert.Equal(ControlType.List, list.Current.ControlType);
		var banana = list.Find(By.Name("Banana"));
		Assert.Equal(ControlType.ListItem, banana.Current.ControlType);
		banana.Select();
		Assert.Equal("Banana", App.Invoke(() => Page.Fruits.SelectedItem));
	}

	[WinUIUiFact]
	public void A_Pivot_is_a_tab_and_its_pages_are_selected_as_tab_items()
	{
		var pivot = App.Find(By.AutomationId("MailPivot"));
		Assert.Equal(ControlType.Tab, pivot.Current.ControlType);
		var sent = App.FindAll(By.AllOf(By.Name("Sent"), By.ControlType(ControlType.TabItem))).First();
		sent.Select();
		Assert.Equal(1, App.Invoke(() => Page.Mail.SelectedIndex));
	}

	[WinUIUiFact]
	public void A_CalendarDatePicker_exposes_its_date_as_the_Value_pattern()
	{
		var due = App.Find(By.AutomationId("DueDate"));
		Assert.Equal("Due", due.Current.Name);
		Assert.Equal(ControlType.Button, due.Current.ControlType);
		var value = (ValuePattern)due.GetCurrentPattern(ValuePattern.Pattern);
		Assert.Equal(string.Empty, value.Current.Value);
		var text = new System.DateTime(2026, 5, 6).ToString("d", System.Globalization.CultureInfo.CurrentCulture);
		value.SetValue(text);
		Assert.Equal(new System.DateTime(2026, 5, 6), App.Invoke(() => Page.Due.Date!.Value.Date));
	}

	[WinUIUiFact]
	public void A_RatingControl_is_a_slider_and_a_determinate_ring_a_read_only_progress_bar()
	{
		var stars = App.Find(By.AutomationId("Stars"));
		Assert.Equal(ControlType.Slider, stars.Current.ControlType);
		stars.SetValue(4);
		Assert.Equal(4, App.Invoke(() => Page.Stars.Value));
		var ring = App.Find(By.AutomationId("Spinner"));
		Assert.Equal(ControlType.ProgressBar, ring.Current.ControlType);
		Assert.Equal(4, ring.GetValue());
		Assert.True(((RangeValuePattern)ring.GetCurrentPattern(RangeValuePattern.Pattern)).Current.IsReadOnly);
	}
}
