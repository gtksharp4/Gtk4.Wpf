using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using WinRT.Interop;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Members of the core types: FrameworkElement, UIElement, Automation, Markup and Windowing.</summary>
public class CoreCoverageMembersTests : GtkTestBase
{
	[DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint command);

	const uint GwHwndNext = 2;

	[Fact]
	public void Language_is_stored_and_BaseUri_is_null_for_an_element_not_loaded_from_markup()
	{
		Run(() =>
		{
			var button = new Button();
			Assert.Equal(string.Empty, button.Language);
			button.Language = "de-DE";
			Assert.Equal("de-DE", button.GetValue(FrameworkElement.LanguageProperty));
			button.Language = null!;
			Assert.Equal(string.Empty, button.Language);
			Assert.Null(button.BaseUri);
		});
	}

	[Fact]
	public void Loading_is_raised_before_Loaded_whichever_was_subscribed_first()
	{
		Run(() =>
		{
			var order = new List<string>();
			var block = new TextBlock { Text = "x" };
			block.Loaded += (s, e) => order.Add("Loaded");
			block.Loading += (s, e) => order.Add("Loading");
			using var host = new LayoutHarness(block, 50, 20);
			Assert.True(LayoutHarness.Pump(() => order.Count >= 2));
			Assert.Equal(new[] { "Loading", "Loaded" }, order.GetRange(0, 2));
		});
	}

	[Fact]
	public void AllowDrop_defaults_to_false_and_reaches_the_peer()
	{
		Run(() =>
		{
			var grid = new Grid();
			Assert.False(grid.AllowDrop);
			grid.AllowDrop = true;
			Assert.True(grid.Peer.AllowDrop);
			grid.AllowDrop = false;
			Assert.False(grid.Peer.AllowDrop);
		});
	}

	static (ScrollViewer Viewer, Rectangle Target, LayoutHarness Host) Scrolling()
	{
		var target = new Rectangle { Height = 20, Margin = new Thickness(0, 240, 0, 0) };
		var stack = new StackPanel();
		stack.Children.Add(new Rectangle { Height = 240 });
		stack.Children.Add(new Rectangle { Height = 20 });
		stack.Children.Add(target);
		stack.Children.Add(new Rectangle { Height = 200 });
		var viewer = new ScrollViewer { Content = stack };
		var host = new LayoutHarness(viewer, 100, 100);
		Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight > 500), "no extent");
		return (viewer, target, host);
	}

	[Fact]
	public void StartBringIntoView_scrolls_the_viewer_the_least_distance_that_shows_the_target()
	{
		Run(() =>
		{
			var (viewer, target, host) = Scrolling();
			using var h = host;
			target.StartBringIntoView();
			Assert.True(LayoutHarness.Pump(() => viewer.VerticalOffset > 0), "no scroll");
			// The target spans 500 to 520 of the content; the viewport shows 100 of it.
			Assert.Equal(420, viewer.VerticalOffset, 2);
			target.StartBringIntoView();
			Assert.Equal(420, viewer.VerticalOffset, 2);
		});
	}

	[Fact]
	public void StartBringIntoView_options_without_ratios_scroll_the_least_distance()
	{
		Run(() =>
		{
			Assert.True(double.IsNaN(new BringIntoViewOptions().VerticalAlignmentRatio));
			Assert.True(double.IsNaN(new BringIntoViewOptions().HorizontalAlignmentRatio));
			var (viewer, target, host) = Scrolling();
			using var h = host;
			target.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = true });
			Assert.True(LayoutHarness.Pump(() => viewer.VerticalOffset > 0), "no scroll");
			Assert.Equal(420, viewer.VerticalOffset, 2);
		});
	}

	[Fact]
	public void StartBringIntoView_honours_the_alignment_ratio_and_a_handler_can_cancel_it()
	{
		Run(() =>
		{
			var (viewer, target, host) = Scrolling();
			using var h = host;
			target.StartBringIntoView(new BringIntoViewOptions { VerticalAlignmentRatio = 0 });
			Assert.True(LayoutHarness.Pump(() => viewer.VerticalOffset > 0));
			Assert.Equal(500, viewer.VerticalOffset, 2);

			viewer.ScrollToVerticalOffset(0);
			BringIntoViewRequestedEventArgs? seen = null;
			viewer.BringIntoViewRequested += (s, e) =>
			{
				seen = e;
				e.Handled = true;
			};
			target.StartBringIntoView();
			Assert.NotNull(seen);
			Assert.Same(target, seen!.TargetElement);
			Assert.Equal(20, seen.TargetRect.Height, 1);
			Assert.Equal(0, viewer.VerticalOffset);
		});
	}

	[Fact]
	public void The_descriptive_automation_properties_are_stored_and_the_mirrored_ones_reach_the_engine()
	{
		Run(() =>
		{
			var button = new Button();
			Assert.Equal(string.Empty, AutomationProperties.GetFullDescription(button));
			AutomationProperties.SetFullDescription(button, "Saves the file");
			Assert.Equal("Saves the file", AutomationProperties.GetFullDescription(button));
			AutomationProperties.SetAcceleratorKey(button, "Ctrl+S");
			Assert.Equal("Ctrl+S", System.Windows.Automation.AutomationProperties.GetAcceleratorKey(button.Peer));
			AutomationProperties.SetItemStatus(button, "Busy");
			Assert.Equal("Busy", System.Windows.Automation.AutomationProperties.GetItemStatus(button.Peer));
			AutomationProperties.SetIsRequiredForForm(button, true);
			Assert.True(System.Windows.Automation.AutomationProperties.GetIsRequiredForForm(button.Peer));
			AutomationProperties.SetPositionInSet(button, 2);
			AutomationProperties.SetSizeOfSet(button, 5);
			AutomationProperties.SetLevel(button, 3);
			AutomationProperties.SetCulture(button, 1031);
			AutomationProperties.SetItemType(button, "File");
			AutomationProperties.SetAccessKey(button, "S");
			AutomationProperties.SetLocalizedControlType(button, "Speichern");
			AutomationProperties.SetIsDialog(button, true);
			Assert.Equal((2, 5, 3, 1031), (AutomationProperties.GetPositionInSet(button),
				AutomationProperties.GetSizeOfSet(button), AutomationProperties.GetLevel(button),
				AutomationProperties.GetCulture(button)));
			Assert.Equal(("File", "S", "Speichern", true), (AutomationProperties.GetItemType(button),
				AutomationProperties.GetAccessKey(button), AutomationProperties.GetLocalizedControlType(button),
				AutomationProperties.GetIsDialog(button)));
			Assert.Throws<ArgumentNullException>(() => AutomationProperties.SetFullDescription(null!, "x"));
		});
	}

	[Fact]
	public void RaiseNotificationEvent_reaches_the_engine_peer_and_the_enums_carry_the_real_values()
	{
		Run(() =>
		{
			Assert.Equal(4, (int)AutomationNotificationKind.Other);
			Assert.Equal(3, (int)AutomationNotificationProcessing.MostRecent);
			var button = new Button { Content = "x" };
			_ = button.Peer.Widget;
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(button);
			var seen = new List<(System.Windows.Automation.AutomationNotificationKind, string?)>();
			System.Windows.Automation.Peers.AutomationPeer.NotificationRaised += Capture;
			try
			{
				peer.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted,
					AutomationNotificationProcessing.All, "Saved", "save");
			}
			finally
			{
				System.Windows.Automation.Peers.AutomationPeer.NotificationRaised -= Capture;
			}
			Assert.Contains((System.Windows.Automation.AutomationNotificationKind.ActionCompleted, "Saved"), seen);

			void Capture(System.Windows.Automation.Peers.AutomationPeer p,
				System.Windows.Automation.AutomationNotificationKind kind,
				System.Windows.Automation.AutomationNotificationProcessing processing, string? text, string? id) =>
				seen.Add((kind, text));
		});
	}

	sealed class Component : IDataTemplateComponent
	{
		public void ProcessBindings(object item, int itemIndex, int phase, out int nextPhase) => nextPhase = -1;

		public void Recycle()
		{
		}
	}

	[Fact]
	public void XamlBindingHelper_keeps_the_template_component_and_accepts_the_rendering_hints()
	{
		Run(() =>
		{
			var element = new Border();
			Assert.Null(XamlBindingHelper.GetDataTemplateComponent(element));
			var component = new Component();
			XamlBindingHelper.SetDataTemplateComponent(element, component);
			Assert.Same(component, XamlBindingHelper.GetDataTemplateComponent(element));
			XamlBindingHelper.SuspendRendering(element);
			XamlBindingHelper.ResumeRendering(element);
			Assert.Throws<ArgumentNullException>(() => XamlBindingHelper.SuspendRendering(null!));
		});
	}

	[Fact]
	public void The_title_bar_theme_defaults_to_the_app_mode_and_is_stored()
	{
		Run(() =>
		{
			var window = new Window();
			try
			{
				Assert.Equal(TitleBarTheme.UseDefaultAppMode, window.AppWindow.TitleBar.PreferredTheme);
				window.AppWindow.TitleBar.PreferredTheme = TitleBarTheme.Dark;
				Assert.Equal(TitleBarTheme.Dark, window.AppWindow.TitleBar.PreferredTheme);
				Assert.Equal(3, (int)TitleBarTheme.Dark);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void BackgroundTransition_is_stored_on_Panel_and_ContentPresenter()
	{
		Run(() =>
		{
			var transition = new BrushTransition();
			Assert.Equal(TimeSpan.FromMilliseconds(83), transition.Duration);
			var grid = new Grid();
			Assert.Null(grid.BackgroundTransition);
			grid.BackgroundTransition = transition;
			Assert.Same(transition, grid.BackgroundTransition);
			var presenter = new ContentPresenter { BackgroundTransition = transition };
			Assert.Same(transition, presenter.BackgroundTransition);
		});
	}

	[Fact]
	public void MoveInZOrder_restacks_the_native_windows_without_activating_them()
	{
		Run(() =>
		{
			Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows lets a client restack its windows.");
			var one = new Window { NoActivate = true, Content = new Grid() };
			var two = new Window { NoActivate = true, Content = new Grid() };
			try
			{
				one.Activate();
				two.Activate();
				IntPtr h1 = WindowNative.GetWindowHandle(one), h2 = WindowNative.GetWindowHandle(two);
				one.AppWindow.MoveInZOrderAtTop();
				Assert.True(IsAbove(h1, h2), "one is not above two");
				one.AppWindow.MoveInZOrderAtBottom();
				Assert.True(IsAbove(h2, h1), "two is not above one");
				two.AppWindow.MoveInZOrderAtBottom();
				one.AppWindow.MoveInZOrderBelow(two.AppWindow.Id);
				Assert.Equal(h1, GetWindow(h2, GwHwndNext));
				one.AppWindow.MoveInZOrderBelow(new WindowId(12345));
				Assert.Equal(h1, GetWindow(h2, GwHwndNext));
			}
			finally
			{
				one.Close();
				two.Close();
			}
		});
	}

	// True when walking down the Z order from a reaches b.
	static bool IsAbove(IntPtr a, IntPtr b)
	{
		for (IntPtr w = GetWindow(a, GwHwndNext); w != IntPtr.Zero; w = GetWindow(w, GwHwndNext))
			if (w == b) return true;
		return false;
	}
}

public class DispatcherTimerTests : GtkTestBase
{
	[Fact]
	public void DispatcherTimer_ticks_on_the_UI_thread_until_stopped()
	{
		Run(() =>
		{
			int ticks = 0;
			var timer = new Microsoft.UI.Xaml.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(10) };
			Assert.False(timer.IsEnabled);
			object? sender = null;
			timer.Tick += (s, e) =>
			{
				sender = s;
				ticks++;
			};
			timer.Start();
			Assert.True(timer.IsEnabled);
			Assert.True(LayoutHarness.Pump(() => ticks >= 3), "ticks " + ticks);
			timer.Stop();
			Assert.False(timer.IsEnabled);
			Assert.Same(timer, sender);
			int after = ticks;
			LayoutHarness.Pump(() => false, 100);
			Assert.Equal(after, ticks);
		});
	}
}
