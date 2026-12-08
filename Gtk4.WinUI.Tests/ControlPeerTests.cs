using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Xunit;
using ExpandCollapseState = Microsoft.UI.Xaml.Automation.ExpandCollapseState;

namespace Gtk4.WinUI.Tests;

/// <summary>The automation peers of the stock controls that have a peer type of their own in WinUI.</summary>
public class ControlPeerTests : GtkTestBase
{
	static AutomationPeer PeerOf(UIElement e) => FrameworkElementAutomationPeer.CreatePeerForElement(e);

	static T Pattern<T>(UIElement e, PatternInterface pattern) where T : class => (T)PeerOf(e).GetPattern(pattern)!;

	[Fact]
	public void Every_control_gets_the_peer_type_control_type_and_class_name_WinUI_gives_it()
	{
		Run(() =>
		{
			var cases = new (UIElement Element, Type Peer, AutomationControlType Type, string Class)[]
			{
				(new AppBarButton(), typeof(AppBarButtonAutomationPeer), AutomationControlType.Button, "AppBarButton"),
				(new AppBarToggleButton(), typeof(AppBarToggleButtonAutomationPeer), AutomationControlType.Button, "AppBarToggleButton"),
				(new DropDownButton(), typeof(DropDownButtonAutomationPeer), AutomationControlType.Button, "DropDownButton"),
				(new RepeatButton(), typeof(RepeatButtonAutomationPeer), AutomationControlType.Button, "RepeatButton"),
				(new SplitButton(), typeof(SplitButtonAutomationPeer), AutomationControlType.SplitButton, "SplitButton"),
				(new ToggleSplitButton(), typeof(ToggleSplitButtonAutomationPeer), AutomationControlType.SplitButton, "ToggleSplitButton"),
				(new AutoSuggestBox(), typeof(AutoSuggestBoxAutomationPeer), AutomationControlType.Group, "AutoSuggestBox"),
				(new CalendarDatePicker(), typeof(CalendarDatePickerAutomationPeer), AutomationControlType.Button, "CalendarDatePicker"),
				(new DatePicker(), typeof(DatePickerAutomationPeer), AutomationControlType.Group, "DatePicker"),
				(new TimePicker(), typeof(TimePickerAutomationPeer), AutomationControlType.Group, "TimePicker"),
				(new Thumb(), typeof(ThumbAutomationPeer), AutomationControlType.Thumb, "Thumb"),
				(new ScrollBar(), typeof(ScrollBarAutomationPeer), AutomationControlType.ScrollBar, "ScrollBar"),
				(new ProgressRing(), typeof(ProgressRingAutomationPeer), AutomationControlType.ProgressBar, "ProgressRing"),
				(new CommandBar(), typeof(AppBarAutomationPeer), AutomationControlType.AppBar, "AppBar"),
				(new FlyoutPresenter(), typeof(FlyoutPresenterAutomationPeer), AutomationControlType.Pane, "FlyoutPresenter"),
				(new MenuFlyoutPresenter(), typeof(MenuFlyoutPresenterAutomationPeer), AutomationControlType.Menu, "MenuFlyoutPresenter"),
				(new ListViewHeaderItem(), typeof(ListViewHeaderItemAutomationPeer), AutomationControlType.Group, "ListViewHeaderItem"),
				(new GridViewHeaderItem(), typeof(GridViewHeaderItemAutomationPeer), AutomationControlType.Group, "GridViewHeaderItem"),
				(new Hub(), typeof(HubAutomationPeer), AutomationControlType.Group, "Hub"),
				(new HubSection(), typeof(HubSectionAutomationPeer), AutomationControlType.ListItem, "HubSection"),
				(new Image(), typeof(ImageAutomationPeer), AutomationControlType.Image, "Image"),
				(new InfoBar(), typeof(InfoBarAutomationPeer), AutomationControlType.StatusBar, "InfoBar"),
				(new PersonPicture(), typeof(PersonPictureAutomationPeer), AutomationControlType.Text, "PersonPicture"),
				(new RatingControl(), typeof(RatingControlAutomationPeer), AutomationControlType.Slider, "RatingControl"),
				(new TeachingTip(), typeof(TeachingTipAutomationPeer), AutomationControlType.Pane, "TeachingTip"),
				(new RichEditBox(), typeof(RichEditBoxAutomationPeer), AutomationControlType.Edit, "RichEditBox"),
				(new RichTextBlock(), typeof(RichTextBlockAutomationPeer), AutomationControlType.Text, "RichTextBlock"),
				(new ItemsRepeater(), typeof(RepeaterAutomationPeer), AutomationControlType.Group, "ItemsRepeater"),
				(new PipsPager(), typeof(PipsPagerAutomationPeer), AutomationControlType.Menu, "PipsPager"),
				(new RadioButtons(), typeof(RadioButtonsAutomationPeer), AutomationControlType.Group, "RadioButtons"),
				(new BreadcrumbBarItem(), typeof(BreadcrumbBarItemAutomationPeer), AutomationControlType.Button, "BreadcrumbBarItem"),
				(new ItemContainer(), typeof(ItemContainerAutomationPeer), AutomationControlType.ListItem, "ItemContainer"),
				(new SelectorBarItem(), typeof(SelectorBarItemAutomationPeer), AutomationControlType.ListItem, "SelectorBarItem"),
				(new ItemsView(), typeof(ItemsViewAutomationPeer), AutomationControlType.List, "ItemsView"),
				(new SemanticZoom(), typeof(SemanticZoomAutomationPeer), AutomationControlType.SemanticZoom, "SemanticZoom"),
				(new MenuFlyoutItem(), typeof(MenuFlyoutItemAutomationPeer), AutomationControlType.MenuItem, "MenuFlyoutItem"),
				(new ToggleMenuFlyoutItem(), typeof(ToggleMenuFlyoutItemAutomationPeer), AutomationControlType.MenuItem, "ToggleMenuFlyoutItem"),
				(new SplitMenuFlyoutItem(), typeof(SplitMenuFlyoutItemAutomationPeer), AutomationControlType.MenuItem, "SplitMenuFlyoutItem"),
				(new ListBox(), typeof(ListBoxAutomationPeer), AutomationControlType.List, "ListBox"),
				(new ListBoxItem(), typeof(ListBoxItemAutomationPeer), AutomationControlType.ListItem, "ListBoxItem"),
				(new FlipView(), typeof(FlipViewAutomationPeer), AutomationControlType.List, "FlipView"),
				(new FlipViewItem(), typeof(FlipViewItemAutomationPeer), AutomationControlType.ListItem, "FlipViewItem"),
				(new Pivot(), typeof(PivotAutomationPeer), AutomationControlType.Tab, "Pivot"),
				(new PivotItem(), typeof(PivotItemAutomationPeer), AutomationControlType.TabItem, "PivotItem"),
				(new GroupItem(), typeof(GroupItemAutomationPeer), AutomationControlType.Group, "GroupItem"),
				(new ScrollPresenter(), typeof(ScrollPresenterAutomationPeer), AutomationControlType.Pane, "ScrollPresenter"),
			};
			foreach (var c in cases)
			{
				var peer = PeerOf(c.Element);
				Assert.True(peer != null && peer.GetType() == c.Peer, $"{c.Element.GetType().Name}: peer {peer?.GetType().Name}");
				Assert.True(c.Type == peer!.GetAutomationControlType(), $"{c.Class}: control type {peer.GetAutomationControlType()}");
				Assert.Equal(c.Class, peer.GetClassName());
			}
		});
	}

	[Fact]
	public void A_derived_control_keeps_the_class_name_of_its_peer_type()
	{
		Run(() => Assert.Equal("AppBarButton", PeerOf(new DerivedAppBarButton()).GetClassName()));
	}

	sealed class DerivedAppBarButton : AppBarButton
	{
	}

	[Fact]
	public void An_AppBarButton_is_named_by_its_label_and_expands_its_flyout()
	{
		Run(() =>
		{
			var button = new AppBarButton { Label = "Save", Flyout = new Flyout { Content = new Border { Width = 40, Height = 20 } } };
			using var h = new LayoutHarness(button, 120, 60);
			var peer = (AppBarButtonAutomationPeer)PeerOf(button);
			Assert.Equal("Save", peer.GetName());
			Assert.Equal(ExpandCollapseState.Collapsed, peer.ExpandCollapseState);
			peer.Expand();
			Assert.True(button.Flyout.IsOpen);
			Assert.Equal(ExpandCollapseState.Expanded, peer.ExpandCollapseState);
			peer.Collapse();
			Assert.False(button.Flyout.IsOpen);
		});
	}

	[Fact]
	public void An_AppBarButton_without_a_flyout_offers_Invoke_but_not_ExpandCollapse()
	{
		Run(() =>
		{
			var button = new AppBarButton { Label = "Plain" };
			var peer = PeerOf(button);
			Assert.Null(peer.GetPattern(PatternInterface.ExpandCollapse));
			Assert.NotNull(peer.GetPattern(PatternInterface.Invoke));
		});
	}

	[Fact]
	public void An_AppBarToggleButton_toggles_through_its_peer()
	{
		Run(() =>
		{
			var button = new AppBarToggleButton { Label = "Bold" };
			var toggle = Pattern<IToggleProvider>(button, PatternInterface.Toggle);
			Assert.Equal("Bold", PeerOf(button).GetName());
			Assert.Equal(ToggleState.Off, toggle.ToggleState);
			toggle.Toggle();
			Assert.True(button.IsChecked);
			Assert.Equal(ToggleState.On, toggle.ToggleState);
		});
	}

	[Fact]
	public void A_DropDownButton_invokes_and_expands_through_its_flyout()
	{
		Run(() =>
		{
			var button = new DropDownButton { Content = "Menu", Flyout = new Flyout { Content = new Border { Width = 40, Height = 20 } } };
			using var h = new LayoutHarness(button, 140, 40);
			var expand = Pattern<IExpandCollapseProvider>(button, PatternInterface.ExpandCollapse);
			Assert.Equal("Menu", PeerOf(button).GetName());
			expand.Expand();
			Assert.True(button.Flyout.IsOpen);
			expand.Collapse();
			Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
		});
	}

	[Fact]
	public void A_SplitButton_invokes_the_primary_part_and_expands_the_flyout()
	{
		Run(() =>
		{
			var split = new SplitButton { Content = "Go", Flyout = new Flyout { Content = new Border { Width = 40, Height = 20 } } };
			using var h = new LayoutHarness(split, 160, 40);
			int clicks = 0;
			split.Click += (s, e) => clicks++;
			var peer = PeerOf(split);
			Assert.Equal("Go", peer.GetName());
			Pattern<IInvokeProvider>(split, PatternInterface.Invoke).Invoke();
			Assert.True(Pump(() => clicks == 1), "the primary part was not invoked");
			var expand = Pattern<IExpandCollapseProvider>(split, PatternInterface.ExpandCollapse);
			expand.Expand();
			Assert.True(split.Flyout.IsOpen);
			expand.Collapse();
			Assert.False(split.Flyout.IsOpen);
		});
	}

	[Fact]
	public void A_ToggleSplitButton_toggles_its_primary_part_and_reports_the_state()
	{
		Run(() =>
		{
			var split = new ToggleSplitButton { Content = "Bold" };
			var toggle = Pattern<IToggleProvider>(split, PatternInterface.Toggle);
			Assert.Equal(ToggleState.Off, toggle.ToggleState);
			toggle.Toggle();
			Assert.True(split.IsChecked);
			Assert.Equal(ToggleState.On, toggle.ToggleState);
			Assert.Null(PeerOf(split).GetPattern(PatternInterface.ExpandCollapse));
		});
	}

	[Fact]
	public void A_disabled_split_button_refuses_the_patterns()
	{
		Run(() =>
		{
			var split = new ToggleSplitButton { Content = "Bold", IsEnabled = false };
			Assert.Throws<System.Windows.Automation.ElementNotEnabledException>(
				() => Pattern<IToggleProvider>(split, PatternInterface.Toggle).Toggle());
			Assert.False(split.IsChecked);
		});
	}

	[Fact]
	public void An_AutoSuggestBox_invoke_submits_the_typed_query()
	{
		Run(() =>
		{
			var box = new AutoSuggestBox { Header = "Search", Text = "cats" };
			string? query = null;
			box.QuerySubmitted += (s, e) => query = e.QueryText;
			Assert.Equal("Search", PeerOf(box).GetName());
			Pattern<IInvokeProvider>(box, PatternInterface.Invoke).Invoke();
			Assert.Equal("cats", query);
		});
	}

	[Fact]
	public void A_CalendarDatePicker_has_a_value_and_invoke_opens_the_calendar()
	{
		Run(() =>
		{
			var picker = new CalendarDatePicker { Header = "Due" };
			var value = Pattern<IValueProvider>(picker, PatternInterface.Value);
			Assert.Equal("Due", PeerOf(picker).GetName());
			Assert.Equal(string.Empty, value.Value);
			value.SetValue(new DateTime(2026, 3, 14).ToString("d", System.Globalization.CultureInfo.CurrentCulture));
			Assert.Equal(new DateTime(2026, 3, 14), picker.Date!.Value.Date);
			Assert.Equal(picker.Date!.Value.Date.ToString("d", System.Globalization.CultureInfo.CurrentCulture), value.Value);
			Assert.Throws<ArgumentException>(() => value.SetValue("not a date"));
			value.SetValue("");
			Assert.Null(picker.Date);
			using var h = new LayoutHarness(picker, 200, 40);
			Pattern<IInvokeProvider>(picker, PatternInterface.Invoke).Invoke();
			Assert.True(picker.IsCalendarOpen);
			Pattern<IInvokeProvider>(picker, PatternInterface.Invoke).Invoke();
			Assert.False(picker.IsCalendarOpen);
		});
	}

	[Fact]
	public void The_pickers_are_named_by_their_header()
	{
		Run(() =>
		{
			Assert.Equal("Birthday", PeerOf(new DatePicker { Header = "Birthday" }).GetName());
			Assert.Equal("Alarm", PeerOf(new TimePicker { Header = "Alarm" }).GetName());
			Assert.Null(PeerOf(new DatePicker()).GetPattern(PatternInterface.Value));
		});
	}

	[Fact]
	public void A_ProgressRing_exposes_a_read_only_range_while_determinate()
	{
		Run(() =>
		{
			var ring = new ProgressRing { IsIndeterminate = false, Minimum = 0, Maximum = 50, Value = 20 };
			var range = Pattern<IRangeValueProvider>(ring, PatternInterface.RangeValue);
			Assert.True(range.IsReadOnly);
			Assert.Equal(0, range.Minimum);
			Assert.Equal(50, range.Maximum);
			Assert.Equal(20, range.Value);
			Assert.Throws<InvalidOperationException>(() => range.SetValue(30));
			ring.IsIndeterminate = true;
			Assert.Null(PeerOf(ring).GetPattern(PatternInterface.RangeValue));
		});
	}

	[Fact]
	public void A_ScrollBar_peer_is_a_range_with_the_orientation_of_the_bar()
	{
		Run(() =>
		{
			var bar = new ScrollBar { Orientation = Orientation.Horizontal, Minimum = 0, Maximum = 100, Value = 25 };
			var peer = PeerOf(bar);
			Assert.IsAssignableFrom<RangeBaseAutomationPeer>(peer);
			Assert.Equal(AutomationOrientation.Horizontal, peer.GetOrientation());
			var range = Pattern<IRangeValueProvider>(bar, PatternInterface.RangeValue);
			Assert.Equal(25, range.Value);
			range.SetValue(60);
			Assert.Equal(60, bar.Value);
			bar.Orientation = Orientation.Vertical;
			Assert.Equal(AutomationOrientation.Vertical, peer.GetOrientation());
		});
	}

	[Fact]
	public void A_RatingControl_is_a_slider_over_zero_to_the_maximum_rating()
	{
		Run(() =>
		{
			var rating = new RatingControl { MaxRating = 5, Caption = "Stars" };
			var range = Pattern<IRangeValueProvider>(rating, PatternInterface.RangeValue);
			Assert.Equal("Stars", PeerOf(rating).GetName());
			Assert.Equal(0, range.Minimum);
			Assert.Equal(0, range.Value);
			Assert.Equal(5, range.Maximum);
			range.SetValue(3);
			Assert.Equal(3, rating.Value);
			Assert.Throws<ArgumentOutOfRangeException>(() => range.SetValue(9));
			rating.IsReadOnly = true;
			Assert.True(range.IsReadOnly);
			Assert.Throws<InvalidOperationException>(() => range.SetValue(1));
		});
	}

	[Fact]
	public void A_RatingControl_serves_the_Value_pattern_with_the_WinUI_strings()
	{
		Run(() =>
		{
			var rating = new RatingControl { MaxRating = 5 };
			var value = Pattern<IValueProvider>(rating, PatternInterface.Value);
			Assert.Equal("Rating Slider", PeerOf(rating).GetLocalizedControlType());
			Assert.Equal("Rating Unset", value.Value);
			rating.PlaceholderValue = 2.5;
			Assert.Equal("Community Rating, " + 2.5.ToString("F1", System.Globalization.CultureInfo.CurrentCulture) + " of 5", value.Value);
			value.SetValue("3");
			Assert.Equal(3, rating.Value);
			Assert.Equal("Rating, 3 of 5", value.Value);
			value.SetValue("not a number");
			Assert.Equal(3, rating.Value);
			rating.IsReadOnly = true;
			Assert.True(value.IsReadOnly);
			Assert.Throws<InvalidOperationException>(() => value.SetValue("1"));
		});
	}

	[Fact]
	public void An_InfoBar_a_PersonPicture_and_a_TeachingTip_are_named_by_their_content()
	{
		Run(() =>
		{
			Assert.Equal("Saved", PeerOf(new InfoBar { Title = "Saved" }).GetName());
			Assert.Equal("Ada Lovelace", PeerOf(new PersonPicture { DisplayName = "Ada Lovelace" }).GetName());
			Assert.Equal("Tip", PeerOf(new TeachingTip { Title = "Tip" }).GetName());
			Assert.Equal("Notes", PeerOf(new RichEditBox { Header = "Notes" }).GetName());
			Assert.Equal("Size", PeerOf(new RadioButtons { Header = "Size" }).GetName());
		});
	}

	[Fact]
	public void An_AppBar_expands_collapses_and_toggles_by_IsOpen()
	{
		Run(() =>
		{
			var bar = new CommandBar();
			var expand = Pattern<IExpandCollapseProvider>(bar, PatternInterface.ExpandCollapse);
			var toggle = Pattern<IToggleProvider>(bar, PatternInterface.Toggle);
			Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
			expand.Expand();
			Assert.True(bar.IsOpen);
			Assert.Equal(ToggleState.On, toggle.ToggleState);
			toggle.Toggle();
			Assert.False(bar.IsOpen);
			Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
			((AppBarAutomationPeer)PeerOf(bar)).Expand();
			((AppBarAutomationPeer)PeerOf(bar)).Collapse();
			Assert.False(bar.IsOpen);
		});
	}

	[Fact]
	public void A_SemanticZoom_toggles_its_views_and_reports_the_zoomed_out_view_as_on()
	{
		Run(() =>
		{
			var zoom = new SemanticZoom { ZoomedInView = new ListView(), ZoomedOutView = new ListView() };
			var toggle = Pattern<IToggleProvider>(zoom, PatternInterface.Toggle);
			Assert.True(zoom.IsZoomedInViewActive);
			Assert.Equal(ToggleState.Off, toggle.ToggleState);
			toggle.Toggle();
			Assert.False(zoom.IsZoomedInViewActive);
			Assert.Equal(ToggleState.On, toggle.ToggleState);
		});
	}

	[Fact]
	public void The_menu_flyout_item_peers_invoke_toggle_and_expand()
	{
		Run(() =>
		{
			var item = new MenuFlyoutItem { Text = "Copy" };
			int clicks = 0;
			item.Click += (s, e) => clicks++;
			Pattern<IInvokeProvider>(item, PatternInterface.Invoke).Invoke();
			Assert.Equal(1, clicks);
			Assert.Equal("Copy", PeerOf(item).GetName());

			var check = new ToggleMenuFlyoutItem { Text = "Wrap" };
			var toggle = Pattern<IToggleProvider>(check, PatternInterface.Toggle);
			Assert.Equal(ToggleState.Off, toggle.ToggleState);
			toggle.Toggle();
			Assert.True(check.IsChecked);
			Assert.Equal(ToggleState.On, toggle.ToggleState);
			Assert.Equal("Wrap", PeerOf(check).GetName());

			var split = new SplitMenuFlyoutItem { Text = "Paste" };
			Assert.Equal(ExpandCollapseState.LeafNode, Pattern<IExpandCollapseProvider>(split, PatternInterface.ExpandCollapse).ExpandCollapseState);
			Assert.NotNull(PeerOf(split).GetPattern(PatternInterface.Invoke));
			split.Items.Add(new MenuFlyoutItem { Text = "Plain" });
			Assert.Equal(ExpandCollapseState.Collapsed, Pattern<IExpandCollapseProvider>(split, PatternInterface.ExpandCollapse).ExpandCollapseState);
		});
	}

	[Fact]
	public void A_disabled_menu_item_refuses_Invoke()
	{
		Run(() =>
		{
			var item = new MenuFlyoutItem { Text = "Copy", IsEnabled = false };
			Assert.Throws<System.Windows.Automation.ElementNotEnabledException>(
				() => Pattern<IInvokeProvider>(item, PatternInterface.Invoke).Invoke());
		});
	}

	[Fact]
	public void A_ListBox_and_its_items_select_through_the_selection_patterns()
	{
		Run(() =>
		{
			var box = new ListBox();
			foreach (var s in new[] { "a", "b", "c" })
				box.Items.Add(s);
			var selection = Pattern<ISelectionProvider>(box, PatternInterface.Selection);
			Assert.False(selection.CanSelectMultiple);
			var second = (ListBoxItem)box.ContainerFromIndex(1);
			Assert.Equal("b", PeerOf(second).GetName());
			var item = Pattern<ISelectionItemProvider>(second, PatternInterface.SelectionItem);
			item.Select();
			Assert.Equal("b", box.SelectedItem);
			Assert.True(item.IsSelected);
			Assert.Single(selection.GetSelection());
			box.SelectionMode = SelectionMode.Multiple;
			Assert.True(selection.CanSelectMultiple);
			Pattern<ISelectionItemProvider>((UIElement)box.ContainerFromIndex(0), PatternInterface.SelectionItem).AddToSelection();
			Assert.Equal(2, selection.GetSelection().Length);
		});
	}

	[Fact]
	public void A_FlipView_selects_its_items_and_the_data_peer_flips_to_one()
	{
		Run(() =>
		{
			var flip = new FlipView();
			foreach (var s in new[] { "one", "two", "three" })
				flip.Items.Add(s);
			var peer = (FlipViewAutomationPeer)PeerOf(flip);
			var data = Assert.IsType<FlipViewItemDataAutomationPeer>(peer.CreateItemAutomationPeer("three"));
			Assert.Equal("three", data.Item);
			Assert.Same(peer, data.ItemsControlAutomationPeer);
			Assert.False(data.IsSelected);
			((IScrollItemProvider)data).ScrollIntoView();
			Assert.Equal(2, flip.SelectedIndex);
			Assert.True(data.IsSelected);
			Assert.Equal(AutomationControlType.ListItem, data.GetAutomationControlType());
			Assert.Equal("FlipViewItem", data.GetClassName());
			Assert.Equal("three", data.GetName());
			Pattern<ISelectionItemProvider>((UIElement)flip.ContainerFromIndex(0), PatternInterface.SelectionItem).Select();
			Assert.Equal(0, flip.SelectedIndex);
		});
	}

	[Fact]
	public void Data_peers_select_by_the_item_whether_or_not_it_has_a_container()
	{
		Run(() =>
		{
			var list = new ListView();
			foreach (var s in new[] { "x", "y", "z" })
				list.Items.Add(s);
			var peer = (ListViewAutomationPeer)PeerOf(list);
			var y = Assert.IsType<ListViewItemDataAutomationPeer>(peer.CreateItemAutomationPeer("y"));
			Assert.Equal("ListViewItem", y.GetClassName());
			y.Select();
			Assert.Equal("y", list.SelectedItem);
			Assert.True(y.IsSelected);
			var z = (ListViewItemDataAutomationPeer)peer.CreateItemAutomationPeer("z");
			Assert.Throws<InvalidOperationException>(() => z.AddToSelection());
			y.RemoveFromSelection();
			Assert.Equal(-1, list.SelectedIndex);
		});
	}

	[Fact]
	public void The_list_peers_create_the_data_peer_of_their_kind()
	{
		Run(() =>
		{
			Assert.IsType<GridViewItemDataAutomationPeer>(((GridViewAutomationPeer)PeerOf(new GridView())).CreateItemAutomationPeer("t"));
			Assert.IsType<ListBoxItemDataAutomationPeer>(((ListBoxAutomationPeer)PeerOf(new ListBox())).CreateItemAutomationPeer("t"));
			Assert.IsType<ComboBoxItemDataAutomationPeer>(((ComboBoxAutomationPeer)PeerOf(new ComboBox())).CreateItemAutomationPeer("t"));
			Assert.IsType<PivotItemDataAutomationPeer>(((PivotAutomationPeer)PeerOf(new Pivot())).CreateItemAutomationPeer("t"));
		});
	}

	[Fact]
	public void A_Pivot_selects_and_scrolls_page_by_page()
	{
		Run(() =>
		{
			var pivot = new Pivot { Title = "Mail" };
			foreach (var h in new[] { "Inbox", "Sent", "Drafts" })
				pivot.Items.Add(new PivotItem { Header = h, Content = new TextBlock { Text = h } });
			var peer = PeerOf(pivot);
			Assert.Equal("Mail", peer.GetName());
			var selection = Pattern<ISelectionProvider>(pivot, PatternInterface.Selection);
			Assert.True(selection.IsSelectionRequired);
			Assert.Equal(0, pivot.SelectedIndex);
			Assert.Equal("Inbox", ((FrameworkElementAutomationPeer)selection.GetSelection().Single().Peer).GetName());
			var scroll = Pattern<IScrollProvider>(pivot, PatternInterface.Scroll);
			Assert.True(scroll.HorizontallyScrollable);
			Assert.False(scroll.VerticallyScrollable);
			Assert.Equal(0, scroll.HorizontalScrollPercent);
			scroll.Scroll(ScrollAmount.LargeIncrement, ScrollAmount.NoAmount);
			Assert.Equal(1, pivot.SelectedIndex);
			Assert.Equal(50, scroll.HorizontalScrollPercent);
			scroll.SetScrollPercent(100, -1);
			Assert.Equal(2, pivot.SelectedIndex);
			scroll.Scroll(ScrollAmount.SmallIncrement, ScrollAmount.NoAmount);
			Assert.Equal(2, pivot.SelectedIndex);
			Assert.Throws<InvalidOperationException>(() => scroll.Scroll(ScrollAmount.NoAmount, ScrollAmount.LargeIncrement));
			var page = (PivotItem)pivot.ContainerFromIndex(1);
			Assert.Equal("Sent", PeerOf(page).GetName());
			var data = (PivotItemDataAutomationPeer)((PivotAutomationPeer)peer).CreateItemAutomationPeer(pivot.Items[0]);
			Assert.Equal(AutomationControlType.TabItem, data.GetAutomationControlType());
			data.Select();
			Assert.Equal(0, pivot.SelectedIndex);
			Assert.True(data.IsSelected);
			Assert.Throws<InvalidOperationException>(() => data.RemoveFromSelection());
		});
	}

	[Fact]
	public void A_pivot_page_peer_selects_its_page()
	{
		Run(() =>
		{
			var pivot = new Pivot();
			pivot.Items.Add(new PivotItem { Header = "One" });
			pivot.Items.Add(new PivotItem { Header = "Two" });
			var second = (UIElement)pivot.ContainerFromIndex(1);
			var item = Pattern<ISelectionItemProvider>(second, PatternInterface.SelectionItem);
			Assert.False(item.IsSelected);
			item.Select();
			Assert.Equal(1, pivot.SelectedIndex);
			Assert.True(item.IsSelected);
			Assert.Same(pivot, ((FrameworkElementAutomationPeer)item.SelectionContainer.Peer).Owner);
		});
	}

	[Fact]
	public void A_HubSection_scrolls_into_view_and_the_hub_and_section_are_named_by_header()
	{
		Run(() =>
		{
			var hub = new Hub { Header = "Home" };
			for (int i = 0; i < 5; i++)
			{
				hub.Sections.Add(new HubSection
				{
					Header = i == 0 ? "News" : "Section " + i,
					Width = 300,
					ContentTemplate = GtkTemplateRuntime.CreateDataTemplate(
						owner => new Border { Width = 300, Height = 120 }),
				});
			}
			var section = hub.Sections[0];
			var target = hub.Sections[3];
			Assert.Equal("Home", PeerOf(hub).GetName());
			Assert.Equal("News", PeerOf(section).GetName());
			Assert.NotNull(PeerOf(section).GetPattern(PatternInterface.ScrollItem));
			using var h = new LayoutHarness(hub, 700, 300);
			Assert.True(LayoutHarness.Pump(() => hub.Sections.All(s => s.ActualWidth > 0) && hub.SectionsInView.Count > 0));
			Assert.DoesNotContain(target, hub.SectionsInView);
			Assert.Equal(0, hub.Scroller.HorizontalOffset);
			Pattern<IScrollItemProvider>(target, PatternInterface.ScrollItem).ScrollIntoView();
			Assert.True(LayoutHarness.Pump(() => hub.SectionsInView.Contains(target) && hub.Scroller.HorizontalOffset > 0));
			Assert.InRange(hub.Scroller.HorizontalOffset, 1, hub.Scroller.ScrollableWidth + 1);
		});
	}

	[Fact]
	public void A_list_without_a_peer_of_its_own_makes_data_peers_of_its_kind()
	{
		Run(() =>
		{
			var items = (ItemsControlAutomationPeer)PeerOf(new ItemsControl());
			Assert.IsType<ItemAutomationPeer>(items.CreateItemAutomationPeer("a"));
			var selector = (ItemsControlAutomationPeer)PeerOf(new SelectorStub());
			Assert.IsType<SelectorItemAutomationPeer>(selector.CreateItemAutomationPeer("a"));
			var presenter = (ItemsControlAutomationPeer)PeerOf(new MenuFlyoutPresenter());
			Assert.NotNull(presenter.CreateItemAutomationPeer("a"));
		});
	}

	sealed class SelectorStub : Selector
	{
	}

	[Fact]
	public void A_BreadcrumbBarItem_invoke_raises_ItemClicked_except_for_the_current_location()
	{
		Run(() =>
		{
			var bar = new BreadcrumbBar();
			bar.ItemsSource = new List<string> { "Home", "Docs", "Here" };
			int clicked = -1;
			bar.ItemClicked += (s, e) => clicked = e.Index;
			using var h = new LayoutHarness(bar, 400, 40);
			var crumbs = Enumerable.Range(0, 3).Select(i => (BreadcrumbBarItem)bar.Crumb(i)).ToArray();
			Assert.Equal("Docs", PeerOf(crumbs[1]).GetName());
			Pattern<IInvokeProvider>(crumbs[1], PatternInterface.Invoke).Invoke();
			Assert.Equal(1, clicked);
			clicked = -1;
			Pattern<IInvokeProvider>(crumbs[2], PatternInterface.Invoke).Invoke();
			Assert.Equal(-1, clicked);
		});
	}

	[Fact]
	public void A_SelectorBar_item_selects_through_its_peer()
	{
		Run(() =>
		{
			var bar = new SelectorBar();
			var a = new SelectorBarItem { Text = "A" };
			var b = new SelectorBarItem { Text = "B" };
			bar.Items.Add(a);
			bar.Items.Add(b);
			Assert.Equal("B", PeerOf(b).GetName());
			var item = Pattern<ISelectionItemProvider>(b, PatternInterface.SelectionItem);
			item.Select();
			Assert.True(b.IsSelected);
			Assert.Same(b, bar.SelectedItem);
			Assert.True(item.IsSelected);
			Assert.Throws<InvalidOperationException>(() => item.RemoveFromSelection());
		});
	}

	[Fact]
	public void The_flyout_presenter_peers_are_panes()
	{
		Run(() =>
		{
			Assert.IsType<DatePickerFlyoutPresenterAutomationPeer>(PeerOf(new DatePickerFlyoutPresenter()));
			Assert.IsType<TimePickerFlyoutPresenterAutomationPeer>(PeerOf(new TimePickerFlyoutPresenter()));
			Assert.IsType<ListPickerFlyoutPresenterAutomationPeer>(PeerOf(new ListPickerFlyoutPresenter()));
			Assert.IsType<PickerFlyoutPresenterAutomationPeer>(PeerOf(new PickerFlyoutPresenter()));
		});
	}
}
