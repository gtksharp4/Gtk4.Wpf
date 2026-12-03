using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Expander: toggling, events, layout per direction, disabled state and automation.</summary>
public class ExpanderDepthTests : GtkTestBase
{
	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	[Fact]
	public void Expanding_comes_before_the_content_shows_and_Collapsed_after_it_hides()
	{
		Run(() =>
		{
			var body = new Border { Height = 40 };
			var expander = new Expander { Header = "H", Content = body, Width = 200 };
			using var h = new LayoutHarness(expander, 200, 300);
			var log = new List<string>();
			expander.Expanding += (s, e) => log.Add("expanding:" + expander.IsExpanded);
			expander.Collapsed += (s, e) => log.Add("collapsed:" + expander.IsExpanded);
			Tap(expander.HeaderRow);
			Assert.True(LayoutHarness.Pump(() => body.Peer.Widget.IsMapped));
			Tap(expander.HeaderRow);
			Assert.Equal(new[] { "expanding:True", "collapsed:False" }, log);
		});
	}

	[Fact]
	public void A_disabled_Expander_ignores_the_header_tap()
	{
		Run(() =>
		{
			var expander = new Expander { Header = "H", Content = new Border(), IsEnabled = false };
			Tap(expander.HeaderRow);
			Assert.False(expander.IsExpanded);
		});
	}

	[Fact]
	public void Setting_IsExpanded_twice_raises_the_event_once()
	{
		Run(() =>
		{
			var expander = new Expander { Header = "H", Content = new Border() };
			var count = 0;
			expander.Expanding += (s, e) => count++;
			expander.IsExpanded = true;
			expander.IsExpanded = true;
			Assert.Equal(1, count);
		});
	}

	[Fact]
	public void An_Expander_declared_expanded_shows_its_content_at_once_in_a_window()
	{
		Run(() =>
		{
			var body = new Border { Height = 40 };
			var expander = new Expander { Header = "H", Content = body, IsExpanded = true, Width = 200 };
			using var h = new LayoutHarness(expander, 200, 300);
			Assert.True(LayoutHarness.Pump(() => body.Peer.Widget.IsMapped));
			Assert.True(h.Allocation(body).Y >= h.Allocation(expander.HeaderRow).Height - 1);
		});
	}

	[Fact]
	public void The_content_takes_its_height_below_the_header_only_while_expanded()
	{
		Run(() =>
		{
			var body = new Border { Height = 80 };
			var expander = new Expander { Header = "H", Content = body, Width = 200, VerticalAlignment = VerticalAlignment.Top };
			using var h = new LayoutHarness(expander, 200, 300);
			expander.VerticalAlignment = VerticalAlignment.Top;
			Assert.False(body.Peer.IsVisible && body.Peer.Widget.IsMapped);
			expander.IsExpanded = true;
			Assert.True(LayoutHarness.Pump(() => body.Peer.Widget.IsMapped && body.Peer.ActualHeight >= 79));
			expander.IsExpanded = false;
			Assert.True(LayoutHarness.Pump(() => !body.Peer.Widget.IsMapped));
		});
	}

	[Fact]
	public void The_Expander_peer_expands_and_reports_the_state()
	{
		Run(() =>
		{
			var expander = new Expander { Header = "Details", Content = new Border() };
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(expander);
			Assert.IsType<ExpanderAutomationPeer>(peer);
			Assert.Equal("Details", peer.GetName());
			var pattern = (IExpandCollapseProvider)peer.GetPattern(PatternInterface.ExpandCollapse)!;
			Assert.Equal(Microsoft.UI.Xaml.Automation.ExpandCollapseState.Collapsed, pattern.ExpandCollapseState);
			pattern.Expand();
			Assert.True(expander.IsExpanded);
			Assert.Equal(Microsoft.UI.Xaml.Automation.ExpandCollapseState.Expanded, pattern.ExpandCollapseState);
			pattern.Collapse();
			Assert.False(expander.IsExpanded);
		});
	}

	[Fact]
	public void A_disabled_Expander_refuses_expansion_through_automation()
	{
		Run(() =>
		{
			var expander = new Expander { Header = "H", Content = new Border(), IsEnabled = false };
			var pattern = (IExpandCollapseProvider)FrameworkElementAutomationPeer.CreatePeerForElement(expander)
				.GetPattern(PatternInterface.ExpandCollapse)!;
			Assert.Throws<Wpf.Automation.ElementNotEnabledException>(() => pattern.Expand());
			Assert.False(expander.IsExpanded);
		});
	}

	[Fact]
	public void The_header_can_be_a_control_and_the_content_can_change_while_expanded()
	{
		Run(() =>
		{
			var header = new Button { Content = "inside" };
			var expander = new Expander { Header = header, Content = new Border { Height = 10 }, IsExpanded = true };
			using var h = new LayoutHarness(expander, 200, 200);
			Assert.True(LayoutHarness.Pump(() => header.Peer.IsLoaded));
			var replacement = new Border { Height = 60 };
			expander.Content = replacement;
			Assert.True(LayoutHarness.Pump(() => replacement.Peer.IsLoaded && replacement.Peer.ActualHeight > 50));
		});
	}

	[Fact]
	public void The_Expander_follows_the_requested_theme()
	{
		Run(() =>
		{
			var expander = new Expander { Header = "H", Content = new Border() };
			using var h = new LayoutHarness(expander, 200, 100);
			expander.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(ElementTheme.Dark, expander.ActualTheme);
			expander.RequestedTheme = ElementTheme.Light;
			Assert.Equal(ElementTheme.Light, expander.ActualTheme);
		});
	}

	[Fact]
	public void ExpandDirection_Up_puts_the_content_above_the_header()
	{
		Run(() =>
		{
			var body = new Border { Height = 40 };
			var expander = new Expander
			{
				Header = "H", Content = body, ExpandDirection = ExpandDirection.Up, IsExpanded = true, Width = 200,
			};
			expander.VerticalAlignment = VerticalAlignment.Bottom;
			using var h = new LayoutHarness(expander, 200, 300);
			Assert.True(LayoutHarness.Pump(() => body.Peer.Widget.IsMapped));
			Assert.True(h.Allocation(body).Y < h.Allocation(expander.HeaderRow).Y);
		});
	}
}
