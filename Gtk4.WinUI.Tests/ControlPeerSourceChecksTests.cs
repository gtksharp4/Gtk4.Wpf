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
}
