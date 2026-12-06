using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>The activation listener, light dismiss, non-client pointer source and the cross-slide members.</summary>
public class WindowInputTests : GtkTestBase
{
	static IEnumerable<Wpf.DependencyObject> Descendants(Wpf.DependencyObject root)
	{
		foreach (var child in Wpf.LogicalTreeHelper.GetChildren(root).OfType<Wpf.DependencyObject>())
		{
			yield return child;
			foreach (var nested in Descendants(child))
				yield return nested;
		}
	}

	[Fact]
	public void The_activation_listener_follows_the_active_state_of_the_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var id = h.Window.AppWindow.Id;
			var listener = InputActivationListener.GetForWindowId(id);
			Assert.Same(listener, InputActivationListener.GetForWindowId(id));
			Assert.Same(listener, InputActivationListener.GetForIsland(h.XamlRoot.ContentIsland));
			var changes = new List<InputActivationState>();
			listener.InputActivationChanged += (s, e) => changes.Add(s.State);

			h.Window.Peer.NotifyActivation(false);
			Assert.Equal(InputActivationState.Deactivated, listener.State);
			changes.Clear();
			h.Window.Peer.NotifyActivation(true);
			Assert.Equal(InputActivationState.Activated, listener.State);
			h.Window.Peer.NotifyActivation(false);
			Assert.Equal(new[] { InputActivationState.Activated, InputActivationState.Deactivated }, changes);

			Assert.Throws<ArgumentException>(() => InputActivationListener.GetForWindowId(new WindowId(0x55)));
			Assert.Throws<ArgumentNullException>(() => InputActivationListener.GetForIsland(null!));
		});
	}

	[Fact]
	public void The_state_is_None_for_a_hidden_window_and_for_an_island_without_a_window()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var listener = InputActivationListener.GetForWindowId(window.AppWindow.Id);
			Assert.Equal(InputActivationState.None, listener.State);
			var island = Microsoft.UI.Content.ContentIsland.Create(new Microsoft.UI.Composition.Compositor().CreateContainerVisual());
			Assert.Equal(InputActivationState.None, InputActivationListener.GetForIsland(island).State);
			window.Close();
		});
	}

	[Fact]
	public void Light_dismiss_is_raised_when_the_window_loses_activation()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var action = InputLightDismissAction.GetForWindowId(h.Window.AppWindow.Id);
			Assert.Same(action, InputLightDismissAction.GetForWindowId(h.Window.AppWindow.Id));
			int dismissed = 0;
			action.Dismissed += (s, e) => dismissed++;
			h.Window.Peer.NotifyActivation(true);
			Assert.Equal(0, dismissed);
			h.Window.Peer.NotifyActivation(false);
			Assert.Equal(1, dismissed);
			Assert.Throws<ArgumentException>(() => InputLightDismissAction.GetForWindowId(new WindowId(0x56)));
		});
	}

	[Fact]
	public void Caption_rectangles_are_the_drag_rectangles_of_the_title_bar_and_other_regions_are_kept()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var source = InputNonClientPointerSource.GetForWindowId(h.Window.AppWindow.Id);
			Assert.Same(source, InputNonClientPointerSource.GetForWindowId(h.Window.AppWindow.Id));
			var changes = new List<NonClientRegionKind[]>();
			source.RegionsChanged += (s, e) => changes.Add(e.ChangedRegions);
			var rects = new[] { new RectInt32(0, 0, 100, 30), new RectInt32(120, 0, 50, 30) };

			source.SetRegionRects(NonClientRegionKind.Caption, rects);
			Assert.Equal(rects, source.GetRegionRects(NonClientRegionKind.Caption));
			Assert.Equal(rects, h.Window.AppWindow.TitleBar.DragRectangles);
			h.Window.AppWindow.TitleBar.SetDragRectangles(new[] { new RectInt32(1, 2, 3, 4) });
			Assert.Equal(new[] { new RectInt32(1, 2, 3, 4) }, source.GetRegionRects(NonClientRegionKind.Caption));

			source.SetRegionRects(NonClientRegionKind.Passthrough, rects);
			Assert.Equal(rects, source.GetRegionRects(NonClientRegionKind.Passthrough));
			Assert.Empty(source.GetRegionRects(NonClientRegionKind.Icon));
			source.ClearRegionRects(NonClientRegionKind.Passthrough);
			Assert.Empty(source.GetRegionRects(NonClientRegionKind.Passthrough));
			source.ClearRegionRects(NonClientRegionKind.Passthrough);

			Assert.Equal(new[]
			{
				new[] { NonClientRegionKind.Caption },
				new[] { NonClientRegionKind.Caption },
				new[] { NonClientRegionKind.Passthrough },
				new[] { NonClientRegionKind.Passthrough },
			}, changes);

			source.SetRegionRects(NonClientRegionKind.Close, rects);
			changes.Clear();
			source.ClearAllRegionRects();
			Assert.Empty(source.GetRegionRects(NonClientRegionKind.Close));
			Assert.Empty(source.GetRegionRects(NonClientRegionKind.Caption));
			Assert.Equal(2, changes.Count);
			Assert.Throws<ArgumentNullException>(() => source.SetRegionRects(NonClientRegionKind.Caption, null!));
			Assert.Throws<ArgumentOutOfRangeException>(() => source.GetRegionRects((NonClientRegionKind)99));
			Assert.Throws<ArgumentException>(() => InputNonClientPointerSource.GetForWindowId(new WindowId(0x57)));
			Assert.Same(h.Window.DispatcherQueue, source.DispatcherQueue);
		});
	}

	[Fact]
	public void WindowRectChanged_reports_a_resize_with_the_old_and_new_rectangles()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			var source = InputNonClientPointerSource.GetForWindowId(h.Window.AppWindow.Id);
			var seen = new List<WindowRectChangedEventArgs>();
			source.WindowRectChanged += (s, e) => seen.Add(e);
			var before = h.Window.AppWindow.Size;
			h.Window.AppWindow.Resize(new SizeInt32(before.Width + 80, before.Height + 40));
			Assert.True(OverlayHarness.Pump(() => seen.Any(e => e.NewWindowRect.Width == before.Width + 80)));
			var last = seen.Last(e => e.NewWindowRect.Width == before.Width + 80);
			Assert.NotEqual(last.OldWindowRect.Width, last.NewWindowRect.Width);
			Assert.Equal(MoveSizeOperation.SizeBottomRight, last.MoveSizeOperation);
		});
	}

	[Fact]
	public void The_drawn_caption_buttons_report_their_pointer_events_with_their_region()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			var source = InputNonClientPointerSource.GetForWindowId(h.Window.AppWindow.Id);
			var entered = new List<NonClientRegionKind>();
			source.PointerEntered += (s, e) => entered.Add(e.RegionKind);
			h.Window.ExtendsContentIntoTitleBar = true;
			Assert.True(OverlayHarness.Pump(() => Descendants(h.Window.Peer).OfType<WpfC.Button>().Count(b => !b.Focusable) == 3));
			var buttons = Descendants(h.Window.Peer).OfType<WpfC.Button>().Where(b => !b.Focusable).ToList();
			foreach (var button in buttons)
				button.SimulateMouseEnterForTest();
			Assert.Equal(new[] { NonClientRegionKind.Minimize, NonClientRegionKind.Maximize, NonClientRegionKind.Close }, entered);
		});
	}

	[Fact]
	public void CrossSlideThresholds_compare_by_value_and_the_gesture_recognizer_keeps_them()
	{
		var a = new CrossSlideThresholds(1, 2, 3, 4);
		Assert.Equal(a, new CrossSlideThresholds(1, 2, 3, 4));
		Assert.True(a != new CrossSlideThresholds(1, 2, 3, 5));
		Assert.Equal(a.GetHashCode(), new CrossSlideThresholds(1, 2, 3, 4).GetHashCode());
		var recognizer = new GestureRecognizer { CrossSlideThresholds = a };
		Assert.Equal(a, recognizer.CrossSlideThresholds);
		recognizer.MouseWheelParameters.DeltaScale = 2f;
		Assert.Same(recognizer.MouseWheelParameters, recognizer.MouseWheelParameters);
		Assert.Equal(2f, recognizer.MouseWheelParameters.DeltaScale);
		recognizer.CrossSliding += (s, e) => { };
		recognizer.ManipulationInertiaStarting += (s, e) => { };
	}

	[Fact]
	public void The_focus_navigation_host_moves_focus_into_hosted_content_and_reports_departure()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 400);
			using var source = new Microsoft.UI.Xaml.Hosting.DesktopWindowXamlSource();
			var first = new Microsoft.UI.Xaml.Controls.Button { Width = 80, Height = 30 };
			var last = new Microsoft.UI.Xaml.Controls.Button { Width = 80, Height = 30 };
			var panel = new Microsoft.UI.Xaml.Controls.StackPanel();
			panel.Children.Add(first);
			panel.Children.Add(last);
			source.Content = panel;
			source.Initialize(h.Window.AppWindow.Id);
			source.SiteBridge.MoveAndResize(new RectInt32(0, 0, 300, 200));
			source.SiteBridge.Show();
			Assert.True(OverlayHarness.Pump(() => last.Peer.IsLoaded && last.Peer.ActualWidth > 0));

			var host = InputFocusNavigationHost.GetForSiteBridge(source.SiteBridge);
			Assert.Same(host, InputFocusNavigationHost.GetForSiteBridge(source.SiteBridge));
			Assert.False(host.ContainsFocus);
			Assert.Equal(FocusNavigationResult.Moved, host.NavigateFocus(FocusNavigationRequest.Create(FocusNavigationReason.Last)));
			Assert.Same(last, Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement());
			Assert.True(host.ContainsFocus);

			var departed = new List<FocusNavigationReason>();
			host.DepartFocusRequested += (s, e) => departed.Add(e.Request.Reason);
			last.Peer.RaiseKeyDownForTest(System.Windows.Input.Key.Tab);
			Assert.Equal(new[] { FocusNavigationReason.First }, departed);
			last.Peer.SetFocusedInternal(false);
			Assert.False(host.ContainsFocus);

			var empty = Microsoft.UI.Content.ContentIsland.Create(new Microsoft.UI.Composition.Compositor().CreateContainerVisual());
			using var bridge = Microsoft.UI.Content.DesktopChildSiteBridge.Create(h.Window.Compositor, h.Window.AppWindow.Id);
			bridge.Connect(empty);
			var emptyHost = InputFocusNavigationHost.GetForSiteBridge(bridge);
			Assert.Equal(FocusNavigationResult.NoFocusableElements,
				emptyHost.NavigateFocus(FocusNavigationRequest.Create(FocusNavigationReason.First)));
			Assert.False(emptyHost.ContainsFocus);
			Assert.Throws<ArgumentNullException>(() => InputFocusNavigationHost.GetForSiteBridge(null!));
			Assert.Throws<ArgumentNullException>(() => host.NavigateFocus(null!));
		});
	}
}
