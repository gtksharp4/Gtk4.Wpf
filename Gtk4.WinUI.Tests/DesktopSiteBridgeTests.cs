using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The desktop site bridges, ContentSite, ContentSiteEnvironment and the automation provider requests.</summary>
public class DesktopSiteBridgeTests : GtkTestBase
{
	static ContentIsland NewIsland() => ContentIsland.Create(new Compositor().CreateContainerVisual());

	/// <summary>
	/// The thread's DispatcherQueue, created for the test when an earlier Application exit left none, and forgotten again
	/// so later tests still see a thread without one (BitmapImage then delivers its events synchronously).
	/// </summary>
	sealed class ThreadQueue : IDisposable
	{
		readonly bool _created;

		public ThreadQueue()
		{
			Queue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()!;
			if (Queue == null)
			{
				Queue = Microsoft.UI.Dispatching.DispatcherQueue.CreateForCurrentThread();
				_created = true;
			}
		}

		public Microsoft.UI.Dispatching.DispatcherQueue Queue { get; }

		public void Dispose()
		{
			if (_created)
				Microsoft.UI.Dispatching.DispatcherQueue.ResetCurrentThread();
		}
	}

	[Fact]
	public void A_child_bridge_starts_hidden_and_gives_its_island_the_rectangle_in_device_independent_pixels()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			using var bridge = DesktopChildSiteBridge.Create(h.Window.Compositor, h.Window.AppWindow.Id);
			var island = NewIsland();
			bridge.Connect(island);
			float scale = h.Window.DisplayScale;
			Assert.True(DesktopSiteBridge.IsSupported());
			Assert.False(bridge.IsVisible);
			Assert.True(bridge.IsEnabled);
			Assert.False(island.IsSiteVisible);
			Assert.NotEqual(h.Window.AppWindow.Id.Value, bridge.WindowId.Value);
			Assert.Null(Microsoft.UI.Windowing.AppWindow.GetFromWindowId(bridge.WindowId));

			bridge.MoveAndResize(new RectInt32(20, 10, 200, 100));
			Assert.Equal(200 / scale, island.ActualSize.X, 0.01);
			Assert.Equal(100 / scale, island.ActualSize.Y, 0.01);
			Assert.Equal(20 / scale, island.LocalToClientTransformMatrix.M41, 0.01);
			Assert.Equal(10 / scale, island.LocalToClientTransformMatrix.M42, 0.01);

			bridge.Show();
			Assert.True(island.IsSiteVisible);
			bridge.Disable();
			Assert.False(island.IsSiteEnabled);
			Assert.False(bridge.IsEnabled);
			bridge.Enable();
			Assert.True(island.IsSiteEnabled);
			bridge.Hide();
			Assert.False(island.IsSiteVisible);
			Assert.Same(bridge.DispatcherQueue, island.DispatcherQueue);
		});
	}

	[Fact]
	public void Overrides_and_the_site_view_reach_the_content()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			using var bridge = DesktopChildSiteBridge.Create(h.Window.Compositor, h.Window.AppWindow.Id);
			var island = NewIsland();
			bridge.Connect(island);
			bridge.Show();
			var states = new List<ContentIslandStateChangedEventArgs>();
			island.StateChanged += (s, e) => states.Add(e);

			bridge.OverrideScale = 2f;
			Assert.Equal(2f, island.RasterizationScale);
			Assert.Equal(2f, bridge.SiteView.OverrideScale);
			Assert.Contains(states, e => e.DidRasterizationScaleChange);
			bridge.OverrideScale = 0f;
			Assert.Equal(h.Window.DisplayScale, island.RasterizationScale);

			bridge.LayoutDirectionOverride = ContentLayoutDirection.RightToLeft;
			Assert.Equal(ContentLayoutDirection.RightToLeft, island.LayoutDirection);
			Assert.Equal(ContentLayoutDirection.RightToLeft, bridge.SiteView.LayoutDirection);
			bridge.LayoutDirectionOverride = null;
			Assert.Equal(ContentLayoutDirection.LeftToRight, island.LayoutDirection);
		});
	}

	[Fact]
	public void ResizeContentToParentWindow_fills_the_window_and_follows_its_size()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			using var bridge = DesktopChildSiteBridge.Create(h.Window.Compositor, h.Window.AppWindow.Id);
			var island = NewIsland();
			bridge.Connect(island);
			Assert.Equal(ContentSizePolicy.None, bridge.ResizePolicy);
			bridge.ResizePolicy = ContentSizePolicy.ResizeContentToParentWindow;
			Assert.Equal(h.XamlRoot.ContentIsland.ActualSize.X, island.ActualSize.X, 1.0);

			float before = island.ActualSize.X;
			h.Window.AppWindow.Resize(new SizeInt32(560, 420));
			Assert.True(OverlayHarness.Pump(() => Math.Abs(island.ActualSize.X - h.XamlRoot.ContentIsland.ActualSize.X) < 1.0
				&& island.ActualSize.X > before + 20));
		});
	}

	[Fact]
	public void ResizeParentWindowToContent_sizes_the_window_to_the_requested_size()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			using var bridge = DesktopChildSiteBridge.Create(h.Window.Compositor, h.Window.AppWindow.Id);
			var island = NewIsland();
			bridge.Connect(island);
			bridge.ResizePolicy = ContentSizePolicy.ResizeParentWindowToContent;
			float scale = h.Window.DisplayScale;
			island.RequestSize(new Vector2(640 / scale, 330 / scale));
			Assert.True(OverlayHarness.Pump(() => Math.Abs(h.XamlRoot.ContentIsland.ActualSize.X - 640 / scale) < 2.0));
		});
	}

	[Fact]
	public void Bridges_reject_an_unknown_window_and_a_closed_bridge_refuses_calls()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var compositor = h.Window.Compositor;
			Assert.Throws<ArgumentException>(() => DesktopChildSiteBridge.Create(compositor, new Microsoft.UI.WindowId(0x99)));
			Assert.Throws<ArgumentNullException>(() => DesktopChildSiteBridge.Create(null!, h.Window.AppWindow.Id));
			using (var thread = new ThreadQueue())
				Assert.Throws<ArgumentException>(() => DesktopAttachedSiteBridge.CreateFromWindowId(
					thread.Queue, new Microsoft.UI.WindowId(0x99)));

			var bridge = DesktopChildSiteBridge.Create(compositor, h.Window.AppWindow.Id);
			int closed = 0;
			bridge.Closed += () => closed++;
			bridge.Dispose();
			bridge.Dispose();
			Assert.Equal(1, closed);
			Assert.True(bridge.IsClosed);
			Assert.Throws<ObjectDisposedException>(() => bridge.Show());
			Assert.Throws<ObjectDisposedException>(() => bridge.MoveAndResize(new RectInt32(0, 0, 1, 1)));
			Assert.Throws<ObjectDisposedException>(() => bridge.Connect(NewIsland()));
		});
	}

	[Fact]
	public void An_attached_bridge_makes_the_island_the_content_of_the_window_and_follows_its_size()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			using var thread = new ThreadQueue();
			var queue = thread.Queue;
			using var bridge = DesktopAttachedSiteBridge.CreateFromWindowId(queue, h.Window.AppWindow.Id);
			var island = NewIsland();
			bridge.Connect(island);
			Assert.Equal(h.Window.AppWindow.Id.Value, bridge.WindowId.Value);
			Assert.True(island.IsConnected && island.IsSiteVisible);
			Assert.Equal(h.XamlRoot.ContentIsland.ActualSize.X, island.ActualSize.X, 1.0);
			Assert.True(bridge.ProcessesKeyboardInput && bridge.ProcessesPointerInput);
			bridge.ProcessesPointerInput = false;
			Assert.False(island.ProcessesPointerInput);
			Assert.Same(queue, bridge.DispatcherQueue);
			Assert.True(bridge.SiteView.IsConnected);
		});
	}

	[Fact]
	public void A_popup_bridge_is_registered_on_its_parent_and_placed_in_screen_pixels()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var parent = h.XamlRoot.ContentIsland;
			using var popup = DesktopPopupSiteBridge.Create(parent);
			Assert.Same(parent, popup.Parent);
			Assert.Contains(popup, parent.Popups);
			var island = NewIsland();
			popup.Connect(island);
			popup.AnchoringBehavior = PopupAnchor.ParentIsland;
			popup.AnchoringPixelAlignment = ContentCoordinateRoundingMode.Round;
			Assert.Equal(PopupAnchor.ParentIsland, popup.AnchoringBehavior);

			var screenOrigin = parent.CoordinateConverter.ConvertLocalToScreen(new Windows.Foundation.Point(0, 0));
			float scale = h.Window.DisplayScale;
			popup.MoveAndResize(new RectInt32(screenOrigin.X + 50, screenOrigin.Y + 40, 120, 80));
			popup.Show();
			Assert.True(island.IsSiteVisible);
			Assert.Equal(120 / scale, island.ActualSize.X, 0.5);
			Assert.Equal(50 / scale, island.LocalToClientTransformMatrix.M41, 1.0);
			Assert.Equal(40 / scale, island.LocalToClientTransformMatrix.M42, 1.0);

			popup.Dispose();
			Assert.DoesNotContain(popup, parent.Popups);
			Assert.Throws<InvalidOperationException>(() => DesktopPopupSiteBridge.Create(NewIsland()));
			Assert.Throws<ArgumentNullException>(() => DesktopPopupSiteBridge.Create(null!));
		});
	}

	[Fact]
	public void Automation_provider_requests_are_answered_by_the_handlers_of_the_site_and_the_island()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var parent = h.XamlRoot.ContentIsland;
			var link = ChildSiteLink.Create(parent, h.Window.Compositor.CreateContainerVisual());
			var island = NewIsland();
			link.Connect(island);
			Assert.Null(island.ParentAutomationProvider);
			Assert.Null(link.AutomationProvider);
			Assert.Equal(ContentAutomationOptions.None, island.AutomationOption);

			var parentProvider = new object();
			var sibling = new object();
			var rootProvider = new object();
			var own = new object();
			link.ParentAutomationProviderRequested += (s, e) => { e.AutomationProvider = parentProvider; e.Handled = true; };
			link.NextSiblingAutomationProviderRequested += (s, e) => { e.AutomationProvider = sibling; };
			link.FragmentRootAutomationProviderRequested += (s, e) => { e.AutomationProvider = rootProvider; e.Handled = true; };
			island.AutomationProviderRequested += (s, e) => { e.AutomationProvider = own; e.Handled = true; };
			link.AutomationOption = ContentAutomationOptions.FragmentBased;

			Assert.Same(parentProvider, island.ParentAutomationProvider);
			Assert.Null(island.NextSiblingAutomationProvider);
			Assert.Same(rootProvider, island.FragmentRootAutomationProvider);
			Assert.Same(own, link.AutomationProvider);
			Assert.Equal(ContentAutomationOptions.FragmentBased, island.AutomationOption);
			Assert.Equal(ContentAutomationOptions.FragmentBased, link.SiteView.AutomationOption);
			link.Dispose();
		});
	}

	[Fact]
	public void ContentSite_sets_the_state_of_the_hosted_island_and_hears_its_size_requests()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var parent = h.XamlRoot.ContentIsland;
			var link = ChildSiteLink.Create(parent, h.Window.Compositor.CreateContainerVisual());
			var island = NewIsland();
			link.Connect(island);
			var site = new ContentSite(link);

			Assert.True(site.IsConnected);
			site.ActualSize = new Vector2(100, 50);
			Assert.Equal(new Vector2(100, 50), island.ActualSize);
			float scale = site.RasterizationScale;
			site.ClientSize = new SizeInt32((int)(200 * scale), (int)(80 * scale));
			Assert.Equal(200f, island.ActualSize.X, 0.6);
			Assert.Equal(site.View.ClientSize.Width, site.ClientSize.Width);
			site.IsSiteVisible = false;
			Assert.False(island.IsSiteVisible);
			site.IsSiteVisible = true;
			site.IsSiteEnabled = false;
			Assert.False(island.IsSiteEnabled);
			site.LayoutDirection = ContentLayoutDirection.RightToLeft;
			Assert.Equal(ContentLayoutDirection.RightToLeft, island.LayoutDirection);
			site.LocalToParentTransformMatrix = Matrix4x4.CreateTranslation(7, 9, 0);
			Assert.Equal(7f, island.LocalToParentTransformMatrix.M41);
			site.ProcessesPointerInput = false;
			Assert.False(island.ProcessesPointerInput);
			Assert.Equal(parent.RasterizationScale, site.ParentScale);

			var args = new List<bool>();
			site.RequestedStateChanged += (s, e) => args.Add(e.DidRequestedSizeChange);
			island.RequestSize(new Vector2(30, 20));
			island.RequestSize(new Vector2(30, 20));
			Assert.Equal(new[] { true, false }, args);
			Assert.Equal(new Vector2(30, 20), site.RequestedSize);

			var states = 0;
			island.StateChanged += (s, e) => states++;
			var deferral = site.GetIslandStateChangeDeferral();
			site.ActualSize = new Vector2(11, 12);
			Assert.Equal(0, states);
			deferral.Complete();
			Assert.True(states > 0);

			bool closed = false;
			site.Closed += () => closed = true;
			site.Dispose();
			Assert.True(site.IsClosed && closed);
		});
	}

	[Fact]
	public void ContentSiteEnvironment_overrides_what_the_island_sees_and_notifies_settings()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var parent = h.XamlRoot.ContentIsland;
			var link = ChildSiteLink.Create(parent, h.Window.Compositor.CreateContainerVisual());
			var island = NewIsland();
			link.Connect(island);
			var site = new ContentSite(link);
			Assert.Equal(parent.Environment.DisplayScale, island.Environment.DisplayScale);

			var changes = new List<ContentEnvironmentStateChangedEventArgs>();
			var settings = new List<string>();
			island.Environment.StateChanged += (s, e) => changes.Add(e);
			island.Environment.SettingChanged += (s, e) => settings.Add(e.SettingName);

			var env = site.Environment;
			Assert.Same(env, site.Environment);
			Assert.Equal(parent.Environment.AppWindowId.Value, env.AppWindowId.Value);
			env.DisplayScale = 3f;
			env.AppWindowId = new Microsoft.UI.WindowId(0x42);
			env.DisplayId = new Microsoft.UI.DisplayId(0x43);
			Assert.Equal(3f, island.Environment.DisplayScale);
			Assert.Equal(0x42UL, island.Environment.AppWindowId.Value);
			Assert.Equal(0x43UL, island.Environment.DisplayId.Value);
			Assert.Equal(3f, env.View.DisplayScale);
			Assert.True(changes.Count >= 3);
			Assert.Contains(changes, c => c.DidDisplayScaleChange);

			env.NotifySettingChanged("Theme");
			Assert.Equal(new[] { "Theme" }, settings);
			link.Dispose();
		});
	}
}
