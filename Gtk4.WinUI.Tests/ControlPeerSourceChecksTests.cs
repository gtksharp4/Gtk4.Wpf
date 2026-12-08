using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Control types and patterns read against the peers of microsoft-ui-xaml (the open source of the Windows App SDK
/// controls): the answers that differed from the first reading of the layer.
/// </summary>
public class ControlPeerSourceChecksTests : GtkTestBase
{
	static AutomationPeer PeerOf(UIElement e) => FrameworkElementAutomationPeer.CreatePeerForElement(e);

	[Fact]
	public void A_TeachingTip_is_a_window_only_while_it_light_dismisses()
	{
		Run(() =>
		{
			var tip = new TeachingTip();
			Assert.Equal(AutomationControlType.Pane, PeerOf(tip).GetAutomationControlType());
			tip.IsLightDismissEnabled = true;
			Assert.Equal(AutomationControlType.Window, PeerOf(tip).GetAutomationControlType());
		});
	}

	[Fact]
	public void The_media_elements_have_the_custom_control_type_of_their_base_peer()
	{
		Run(() =>
		{
			Assert.Equal(AutomationControlType.Custom, PeerOf(new MediaPlayerElement()).GetAutomationControlType());
			Assert.Equal(AutomationControlType.Custom, PeerOf(new MediaTransportControls()).GetAutomationControlType());
		});
	}

	[Fact]
	public void A_PipsPager_is_a_menu_whose_selection_is_the_pip_of_the_selected_page()
	{
		Run(() =>
		{
			var pager = new PipsPager { NumberOfPages = 5, SelectedPageIndex = 2 };
			using var harness = new LayoutHarness(pager, 300, 40);
			var peer = PeerOf(pager);
			Assert.Equal(AutomationControlType.Menu, peer.GetAutomationControlType());
			var selection = Assert.IsAssignableFrom<ISelectionProvider>(peer.GetPattern(PatternInterface.Selection));
			Assert.False(selection.CanSelectMultiple);
			Assert.True(selection.IsSelectionRequired);
			var selected = Assert.Single(selection.GetSelection());
			var pip = pager.Pips.OfType<Button>().Single(b => (int)b.Tag == 2);
			Assert.Same(pip, ((FrameworkElementAutomationPeer)selected.Peer).Owner);
		});
	}

	[Fact]
	public void An_Expander_is_a_button_RadioButtons_a_group_and_the_split_buttons_split_buttons()
	{
		Run(() =>
		{
			Assert.Equal(AutomationControlType.Button, PeerOf(new Expander()).GetAutomationControlType());
			Assert.Equal(AutomationControlType.Group, PeerOf(new RadioButtons()).GetAutomationControlType());
			Assert.Equal(AutomationControlType.SplitButton, PeerOf(new SplitButton()).GetAutomationControlType());
			Assert.Equal(AutomationControlType.SplitButton, PeerOf(new ToggleSplitButton()).GetAutomationControlType());
			Assert.Equal(AutomationControlType.Group, PeerOf(new Hub()).GetAutomationControlType());
			Assert.Equal(AutomationControlType.ListItem, PeerOf(new HubSection()).GetAutomationControlType());
			Assert.Equal(AutomationControlType.SemanticZoom, PeerOf(new SemanticZoom()).GetAutomationControlType());
		});
	}

	[Fact]
	public void A_NavigationViewItem_is_a_tab_item_in_the_top_navigation_and_a_list_item_otherwise()
	{
		Run(() =>
		{
			var item = new NavigationViewItem { Content = "Home" };
			var view = new NavigationView { PaneDisplayMode = NavigationViewPaneDisplayMode.Left };
			view.MenuItems.Add(item);
			Assert.Equal(AutomationControlType.ListItem, PeerOf(item).GetAutomationControlType());
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.Top;
			Assert.Equal(AutomationControlType.TabItem, PeerOf(item).GetAutomationControlType());
		});
	}
}
