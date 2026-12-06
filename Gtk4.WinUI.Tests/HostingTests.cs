using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.Graphics;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>DesktopWindowXamlSource, XamlIsland, WindowsXamlManager and the desktop site bridges, on real windows.</summary>
public class HostingTests : GtkTestBase
{
	static StackPanel TwoButtons(out Button first, out Button last)
	{
		first = new Button { Content = "first", Width = 80, Height = 30 };
		last = new Button { Content = "last", Width = 80, Height = 30 };
		var panel = new StackPanel();
		panel.Children.Add(first);
		panel.Children.Add(last);
		return panel;
	}

	static void Release(UIElement? element) => element?.Peer.SetFocusedInternal(false);

	[Fact]
	public void The_source_shows_its_content_at_the_rectangle_of_its_bridge_once_shown()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			using var source = new DesktopWindowXamlSource();
			var panel = TwoButtons(out _, out _);
			source.Content = panel;
			Assert.Null(source.SiteBridge);
			source.Initialize(h.Window.AppWindow.Id);
			Assert.NotNull(source.SiteBridge);
			Assert.Same(panel, source.Content);
			float scale = h.Window.DisplayScale;

			source.SiteBridge.MoveAndResize(new RectInt32((int)(40 * scale), (int)(30 * scale), (int)(200 * scale), (int)(120 * scale)));
			Assert.False(source.SiteBridge.IsVisible);
			Assert.False(panel.Peer.IsVisible);

			source.SiteBridge.Show();
			Assert.True(source.SiteBridge.IsVisible);
			Assert.True(OverlayHarness.Pump(() => panel.Peer.IsLoaded && panel.Peer.ActualWidth > 0));
			Assert.True(OverlayHarness.Pump(() => Math.Abs(panel.Peer.ActualWidth - 200) < 1.5));
			var rect = h.Window.RectInOverlay(panel.Peer, null);
			Assert.Equal(40, rect.X, 1.5);
			Assert.Equal(30, rect.Y, 1.5);

			source.SiteBridge.MoveAndResize(new RectInt32((int)(60 * scale), (int)(50 * scale), (int)(160 * scale), (int)(100 * scale)));
			Assert.True(OverlayHarness.Pump(() => Math.Abs(panel.Peer.ActualWidth - 160) < 1.5));

			source.SiteBridge.Hide();
			Assert.True(OverlayHarness.Pump(() => !panel.Peer.IsVisible));
			source.SiteBridge.Show();
			Assert.True(OverlayHarness.Pump(() => panel.Peer.IsVisible));
		});
	}

	[Fact]
	public void Initialize_rejects_an_unknown_window_a_second_call_and_a_disposed_source()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var source = new DesktopWindowXamlSource();
			Assert.Throws<ArgumentException>(() => source.Initialize(new Microsoft.UI.WindowId(0x7777)));
			Assert.Null(source.SiteBridge);
			source.Initialize(h.Window.AppWindow.Id);
			Assert.Throws<InvalidOperationException>(() => source.Initialize(h.Window.AppWindow.Id));
			source.Dispose();
			source.Dispose();
			var bridge = source.SiteBridge!;
			Assert.True(bridge.IsClosed);
			Assert.Throws<ObjectDisposedException>(() => source.Initialize(h.Window.AppWindow.Id));
			Assert.Throws<ObjectDisposedException>(() => source.Content = new Button());
		});
	}

	[Fact]
	public void Disposing_the_source_removes_the_content_from_the_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			int before = h.Window.OverlayCount;
			var source = new DesktopWindowXamlSource();
			source.Initialize(h.Window.AppWindow.Id);
			Assert.Equal(before + 1, h.Window.OverlayCount);
			source.Dispose();
			Assert.Equal(before, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void Closing_the_window_closes_the_bridge()
	{
		Run(() =>
		{
			var h = new OverlayHarness();
			var source = new DesktopWindowXamlSource();
			source.Initialize(h.Window.AppWindow.Id);
			bool closed = false;
			source.SiteBridge.Closed += () => closed = true;
			h.Window.Close();
			Assert.True(OverlayHarness.Pump(() => closed));
			var bridge = source.SiteBridge!;
			Assert.True(bridge.IsClosed);
		});
	}

	[Fact]
	public void NavigateFocus_moves_focus_to_the_first_or_last_element_and_raises_GotFocus()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			using var source = new DesktopWindowXamlSource();
			var panel = TwoButtons(out var first, out var last);
			source.Content = panel;
			source.Initialize(h.Window.AppWindow.Id);
			source.SiteBridge.MoveAndResize(new RectInt32(0, 0, 300, 200));
			source.SiteBridge.Show();
			Assert.True(OverlayHarness.Pump(() => first.Peer.IsLoaded && first.Peer.ActualWidth > 0));
			var got = new List<XamlSourceFocusNavigationReason>();
			source.GotFocus += (s, e) => got.Add(e.Request.Reason);

			Assert.False(source.HasFocus);
			var result = source.NavigateFocus(new XamlSourceFocusNavigationRequest(XamlSourceFocusNavigationReason.First));
			Assert.True(result.WasFocusMoved);
			Assert.Same(first, FocusManager.GetFocusedElement());
			Assert.True(source.HasFocus);
			Assert.Equal(new[] { XamlSourceFocusNavigationReason.First }, got);

			Release(first);
			Assert.False(source.HasFocus);
			Assert.True(source.NavigateFocus(new XamlSourceFocusNavigationRequest(XamlSourceFocusNavigationReason.Last)).WasFocusMoved);
			Assert.Same(last, FocusManager.GetFocusedElement());
			Assert.Equal(2, got.Count);
			Release(last);
		});
	}

	[Fact]
	public void NavigateFocus_without_content_or_focusable_elements_moves_nothing()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			using var source = new DesktopWindowXamlSource();
			source.Initialize(h.Window.AppWindow.Id);
			Assert.False(source.NavigateFocus(new XamlSourceFocusNavigationRequest(XamlSourceFocusNavigationReason.First)).WasFocusMoved);
			source.Content = new TextBlock { Text = "no focus" };
			Assert.False(source.NavigateFocus(new XamlSourceFocusNavigationRequest(XamlSourceFocusNavigationReason.Last)).WasFocusMoved);
			Assert.Throws<ArgumentNullException>(() => source.NavigateFocus(null!));
		});
	}

	[Fact]
	public void Tab_past_the_last_element_and_Shift_Tab_before_the_first_ask_the_host_to_take_focus()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			using var source = new DesktopWindowXamlSource();
			var panel = TwoButtons(out var first, out var last);
			source.Content = panel;
			source.Initialize(h.Window.AppWindow.Id);
			source.SiteBridge.MoveAndResize(new RectInt32(0, 0, 300, 200));
			source.SiteBridge.Show();
			Assert.True(OverlayHarness.Pump(() => last.Peer.IsLoaded && last.Peer.ActualWidth > 0));
			var taken = new List<XamlSourceFocusNavigationReason>();
			source.TakeFocusRequested += (s, e) => taken.Add(e.Request.Reason);

			first.Focus(FocusState.Programmatic);
			first.Peer.RaiseKeyDownForTest(WpfInput.Key.Tab);
			Assert.Empty(taken);
			first.Peer.RaiseKeyDownForTest(WpfInput.Key.Tab, WpfInput.ModifierKeys.Shift);
			Assert.Equal(new[] { XamlSourceFocusNavigationReason.Last }, taken);

			last.Focus(FocusState.Programmatic);
			last.Peer.RaiseKeyDownForTest(WpfInput.Key.Tab);
			Assert.Equal(new[] { XamlSourceFocusNavigationReason.Last, XamlSourceFocusNavigationReason.First }, taken);
			Release(last);
		});
	}

	[Fact]
	public void Bridges_of_one_window_are_ordered_and_MoveInZOrder_reorders_their_content()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			using var a = new DesktopWindowXamlSource();
			using var b = new DesktopWindowXamlSource();
			a.Initialize(h.Window.AppWindow.Id);
			b.Initialize(h.Window.AppWindow.Id);
			var hosts = h.Window.OverlayRoot.Children;
			var hostA = hosts.Cast<System.Windows.UIElement>().First(e => e is System.Windows.Controls.Grid g && g != h.Root.Peer);
			int indexA = hosts.IndexOf(hostA);
			a.SiteBridge.MoveInZOrderAtTop();
			Assert.True(hosts.IndexOf(hostA) > indexA);
			a.SiteBridge.MoveInZOrderAtBottom();
			Assert.Equal(indexA, hosts.IndexOf(hostA));
			a.SiteBridge.MoveInZOrderBelow(b.SiteBridge.WindowId);
			Assert.Equal(indexA, hosts.IndexOf(hostA));
			Assert.Throws<ArgumentException>(() => a.SiteBridge.MoveInZOrderBelow(new Microsoft.UI.WindowId(0x1234)));
		});
	}

	[Fact]
	public void A_XamlIsland_shows_its_content_in_the_site_that_hosts_its_island()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			using var island = new XamlIsland();
			var content = new Border { Width = 50, Height = 40 };
			island.Content = content;
			Assert.Same(content, island.Content);
			Assert.False(island.ContentIsland.IsConnected);

			var compositor = h.Window.Compositor;
			using var bridge = DesktopChildSiteBridge.Create(compositor, h.Window.AppWindow.Id);
			bridge.Connect(island.ContentIsland);
			Assert.True(island.ContentIsland.IsConnected);
			bridge.MoveAndResize(new RectInt32(10, 10, 120, 90));
			bridge.Show();
			Assert.True(OverlayHarness.Pump(() => content.Peer.IsLoaded && content.Peer.IsVisible));
			Assert.True(OverlayHarness.Pump(() => content.Peer.ActualWidth > 0));

			bridge.Hide();
			Assert.True(OverlayHarness.Pump(() => !content.Peer.IsVisible));
			island.Dispose();
			Assert.True(island.ContentIsland.IsClosed);
			Assert.Throws<ObjectDisposedException>(() => island.Content = new Border());
		});
	}

	[Fact]
	public void WindowsXamlManager_initializes_the_thread_and_raises_the_shutdown_event_after_the_last_dispose()
	{
		Run(() =>
		{
			// The queue the manager creates outlives it; forget it so later tests see the thread as they left it.
			bool hadQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread() != null;
			try
			{
				var first = WindowsXamlManager.InitializeForCurrentThread();
				var second = WindowsXamlManager.InitializeForCurrentThread();
				Assert.NotSame(first, second);
				Assert.NotNull(Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());
				Assert.NotNull(WindowsXamlManager.GetForCurrentThread());
				int raised = 0;
				Microsoft.UI.Xaml.Hosting.XamlShutdownCompletedOnThreadEventArgs? args = null;
				first.XamlShutdownCompletedOnThread += (s, e) => { raised++; args = e; };
				second.XamlShutdownCompletedOnThread += (s, e) => raised++;

				first.Dispose();
				Assert.NotNull(WindowsXamlManager.GetForCurrentThread());
				Pump(() => raised > 0, 300);
				Assert.Equal(0, raised);

				second.Dispose();
				Assert.True(OverlayHarness.Pump(() => raised == 2));
				Assert.Null(WindowsXamlManager.GetForCurrentThread());
				Assert.NotNull(args!.GetDispatcherQueueDeferral());
				first.Dispose();
				Assert.Equal(2, raised);
			}
			finally
			{
				if (!hadQueue)
					Microsoft.UI.Dispatching.DispatcherQueue.ResetCurrentThread();
			}
		});
	}
}
