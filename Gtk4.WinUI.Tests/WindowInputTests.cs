using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Graphics;
using WinRT.Interop;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfMedia = System.Windows.Media;

namespace Gtk4.WinUI.Tests;

/// <summary>Window events, the custom title bar, AppWindow, presenters, handles and the backdrop fallback.</summary>
public class WindowInputTests : GtkTestBase
{
	static Window NewWindow(UIElement? content = null) => new Window { NoActivate = true, Content = content! };

	[Fact]
	public void Title_is_shared_between_Window_and_AppWindow()
	{
		Run(() =>
		{
			var window = NewWindow();
			window.Title = "One";
			Assert.Equal("One", window.AppWindow.Title);
			window.AppWindow.Title = "Two";
			Assert.Equal("Two", window.Title);
		});
	}

	[Fact]
	public void VisibilityChanged_is_raised_when_the_window_shows_and_hides()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			var seen = new List<bool>();
			var changes = new List<bool>();
			window.VisibilityChanged += (s, e) => seen.Add(e.Visible);
			window.AppWindow.Changed += (s, e) => changes.Add(e.DidVisibilityChange);
			try
			{
				window.Activate();
				Assert.True(Pump(() => window.Visible));
				window.AppWindow.Hide();
				Assert.True(Pump(() => !window.Visible));
				Assert.Contains(true, seen);
				Assert.Contains(false, seen);
				Assert.Contains(true, changes);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void SizeChanged_is_raised_when_the_window_is_resized()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			Windows.Foundation.Size? last = null;
			window.SizeChanged += (s, e) => last = e.Size;
			try
			{
				window.AppWindow.Resize(new SizeInt32(420, 310));
				window.Activate();
				Assert.True(Pump(() => last is { Width: > 0 }));
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void AppWindow_Closing_can_cancel_the_close_and_Closed_follows_an_accepted_one()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			var log = new List<string>();
			bool cancel = true;
			window.AppWindow.Closing += (s, e) => { log.Add("closing"); e.Cancel = cancel; };
			window.Closed += (s, e) => log.Add("closed");
			window.AppWindow.Destroying += (s, e) => log.Add("destroying");
			window.ExtendsContentIntoTitleBar = true;
			window.Activate();
			var host = Assert.IsType<WpfC.Grid>(window.Peer.Content);
			var buttons = Assert.IsType<WpfC.StackPanel>(host.Children[1]!);
			var close = (WpfC.Button)buttons.Children[2]!;
			// The caption close button stands in for the system button: a close by the user.
			close.ClickFromAccelerator();
			Assert.Equal(new[] { "closing" }, log);
			cancel = false;
			close.ClickFromAccelerator();
			Assert.Equal(new[] { "closing", "closing", "closed", "destroying" }, log);
		});
	}

	[Fact]
	public void Window_Close_does_not_raise_Closing_so_a_confirm_then_Close_pattern_closes()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			int closing = 0, closed = 0;
			window.AppWindow.Closing += (s, e) => { closing++; e.Cancel = true; };
			window.Closed += (s, e) => closed++;
			window.Activate();
			window.Close();
			Assert.Equal(0, closing);
			Assert.Equal(1, closed);
		});
	}

	[Fact]
	public void AppWindow_Destroy_bypasses_Closing_and_Closed_Handled_and_keeps_subscribers()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			int closing = 0, closed = 0;
			window.AppWindow.Closing += (s, e) => { closing++; e.Cancel = true; };
			window.Closed += (s, e) => { closed++; e.Handled = true; };
			window.Activate();
			window.AppWindow.Destroy();
			Assert.Equal(0, closing);
			Assert.Equal(1, closed);
			Assert.False(window.Visible);
		});
	}

	[Fact]
	public void Maximize_raises_AppWindow_Changed_once()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			try
			{
				window.Activate();
				int changed = 0;
				window.AppWindow.Changed += (s, e) => { if (e.DidPresenterChange) changed++; };
				((OverlappedPresenter)window.AppWindow.Presenter).Maximize();
				Assert.Equal(1, changed);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void Closed_Handled_cancels_the_close()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			bool handle = true;
			int closed = 0;
			window.Closed += (s, e) => { closed++; e.Handled = handle; };
			window.Activate();
			window.Close();
			Assert.True(window.Visible);
			handle = false;
			window.Close();
			Assert.Equal(2, closed);
		});
	}

	[Fact]
	public void ExtendsContentIntoTitleBar_removes_the_native_decoration_and_adds_caption_buttons()
	{
		Run(() =>
		{
			var content = new StackPanel();
			var window = NewWindow(content);
			try
			{
				window.Activate();
				var native = (Gtk.Window)window.Peer.Widget;
				Assert.True(native.Decorated);

				window.ExtendsContentIntoTitleBar = true;
				Assert.True(window.AppWindow.TitleBar.ExtendsContentIntoTitleBar);
				Assert.False(native.Decorated);
				var host = Assert.IsType<WpfC.Grid>(window.Peer.Content);
				Assert.Same(content.Peer, host.Children[0]);
				var buttons = Assert.IsType<WpfC.StackPanel>(host.Children[1]!);
				Assert.Equal(3, buttons.Children.Count);
				Assert.Equal(138, window.AppWindow.TitleBar.RightInset);

				window.ExtendsContentIntoTitleBar = false;
				Assert.True(native.Decorated);
				Assert.Same(content.Peer, window.Peer.Content);
				Assert.Equal(0, window.AppWindow.TitleBar.RightInset);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_caption_buttons_maximise_restore_and_close_the_window()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			bool closed = false;
			window.Closed += (s, e) => closed = true;
			window.ExtendsContentIntoTitleBar = true;
			var buttons = (WpfC.StackPanel)((WpfC.Grid)window.Peer.Content!).Children[1]!;
			var minimize = (WpfC.Button)buttons.Children[0]!;
			var maximize = (WpfC.Button)buttons.Children[1]!;
			var close = (WpfC.Button)buttons.Children[2]!;

			maximize.ClickFromAccelerator();
			Assert.Equal(Wpf.WindowState.Maximized, window.Peer.WindowState);
			Assert.Equal(OverlappedPresenterState.Maximized, ((OverlappedPresenter)window.AppWindow.Presenter).State);
			maximize.ClickFromAccelerator();
			Assert.Equal(Wpf.WindowState.Normal, window.Peer.WindowState);
			minimize.ClickFromAccelerator();
			Assert.Equal(Wpf.WindowState.Minimized, window.Peer.WindowState);
			window.Peer.WindowState = Wpf.WindowState.Normal;

			window.Activate();
			close.ClickFromAccelerator();
			Assert.True(closed);
		});
	}

	[Fact]
	public void SetTitleBar_sizes_the_drag_strip_from_the_element_and_the_height_option_overrides_it()
	{
		Run(() =>
		{
			var bar = new Grid { Height = 40 };
			var content = new StackPanel();
			content.Children.Add(bar);
			var window = NewWindow(content);
			window.ExtendsContentIntoTitleBar = true;
			window.SetTitleBar(bar);
			try
			{
				window.Activate();
				Assert.True(Pump(() => bar.Peer.ActualHeight > 0));
				Assert.Equal(40, window.AppWindow.TitleBar.Height);
				Assert.Equal(40, (int)System.Windows.Shell.WindowChrome.GetWindowChrome(window.Peer)!.CaptionHeight);

				window.AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
				Assert.Equal(48, window.AppWindow.TitleBar.Height);
				window.AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Collapsed;
				Assert.Equal(0, window.AppWindow.TitleBar.Height);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void Caption_button_colours_come_from_AppWindowTitleBar()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			window.ExtendsContentIntoTitleBar = true;
			window.AppWindow.TitleBar.ButtonBackgroundColor = Colors.Red;
			window.AppWindow.TitleBar.ButtonForegroundColor = Colors.Blue;
			var buttons = (WpfC.StackPanel)((WpfC.Grid)window.Peer.Content!).Children[1];
			var first = (WpfC.Button)buttons.Children[0]!;
			Assert.Equal(WpfMedia.Color.FromRgb(255, 0, 0), ((WpfMedia.SolidColorBrush)first.Background!).Color);
			Assert.Equal(WpfMedia.Color.FromRgb(0, 0, 255), ((WpfMedia.SolidColorBrush)first.Foreground!).Color);
		});
	}

	[Fact]
	public void The_TitleBar_control_keeps_its_buttons_clickable_in_the_drag_strip()
	{
		Run(() =>
		{
			var titleBar = new TitleBar { IsBackButtonVisible = true };
			var content = new StackPanel();
			content.Children.Add(titleBar);
			var window = NewWindow(content);
			window.ExtendsContentIntoTitleBar = true;
			window.SetTitleBar(titleBar);
			var grid = (WpfC.Grid)titleBar.Peer;
			bool found = false;
			foreach (var child in grid.Children)
				if (child is WpfC.Button button)
				{
					found = true;
					Assert.True(System.Windows.Shell.WindowChrome.GetIsHitTestVisibleInChrome(button));
				}
			Assert.True(found);
		});
	}

	[Fact]
	public void Move_is_remembered_before_the_window_is_shown_and_applied_after()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			try
			{
				window.AppWindow.Move(new PointInt32(120, 90));
				Assert.Equal(new PointInt32(120, 90), window.AppWindow.Position);
				window.Activate();
				Assert.True(Pump(() => window.Visible));
				if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
				{
					// The native window reports where the layer put it.
					Assert.True(Pump(() => window.AppWindow.Position.Equals(new PointInt32(120, 90))));
					window.AppWindow.Move(new PointInt32(200, 150));
					Assert.Equal(new PointInt32(200, 150), window.AppWindow.Position);
				}
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_overlapped_presenter_follows_and_drives_the_window_state()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			var presenter = Assert.IsType<OverlappedPresenter>(window.AppWindow.Presenter);
			Assert.Equal(AppWindowPresenterKind.Overlapped, presenter.Kind);
			Assert.Equal(OverlappedPresenterState.Restored, presenter.State);
			presenter.Maximize();
			Assert.Equal(OverlappedPresenterState.Maximized, presenter.State);
			Assert.Equal(Wpf.WindowState.Maximized, window.Peer.WindowState);
			presenter.Minimize();
			Assert.Equal(OverlappedPresenterState.Minimized, presenter.State);
			presenter.Restore();
			Assert.Equal(OverlappedPresenterState.Restored, presenter.State);

			presenter.IsResizable = false;
			Assert.Equal(Wpf.ResizeMode.NoResize, window.Peer.ResizeMode);
			presenter.PreferredMinimumWidth = 300;
			presenter.PreferredMaximumHeight = 700;
			Assert.Equal(300, window.Peer.MinWidth);
			Assert.Equal(700, window.Peer.MaxHeight);
			presenter.SetBorderAndTitleBar(false, false);
			Assert.Equal(Wpf.WindowStyle.None, window.Peer.WindowStyle);
			Assert.False(presenter.HasTitleBar);
		});
	}

	[Fact]
	public void SetPresenter_switches_presenters_raises_Changed_and_rejects_compact_overlay()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			bool presenterChanged = false;
			window.AppWindow.Changed += (s, e) => presenterChanged |= e.DidPresenterChange;
			var dialog = OverlappedPresenter.CreateForDialog();
			window.AppWindow.SetPresenter(dialog);
			Assert.Same(dialog, window.AppWindow.Presenter);
			Assert.Equal(Wpf.ResizeMode.NoResize, window.Peer.ResizeMode);
			Assert.True(presenterChanged);

			window.AppWindow.SetPresenter(AppWindowPresenterKind.Overlapped);
			Assert.Equal(AppWindowPresenterKind.Overlapped, window.AppWindow.Presenter.Kind);
			Assert.Equal(Wpf.ResizeMode.CanResize, window.Peer.ResizeMode);
			window.AppWindow.SetPresenter(AppWindowPresenterKind.CompactOverlay);
			Assert.Equal(AppWindowPresenterKind.CompactOverlay, window.AppWindow.Presenter.Kind);
			Assert.Throws<ArgumentNullException>(() => window.AppWindow.SetPresenter((AppWindowPresenter)null!));
		});
	}

	[Fact]
	public void The_full_screen_presenter_makes_the_native_window_full_screen()
	{
		Run(() =>
		{
			var window = NewWindow(new StackPanel());
			var native = (Gtk.Window)window.Peer.Widget;
			window.AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
			Assert.Equal(AppWindowPresenterKind.FullScreen, window.AppWindow.Presenter.Kind);
			Assert.True(native.Fullscreened);
			window.AppWindow.SetPresenter(AppWindowPresenterKind.Default);
			Assert.False(native.Fullscreened);
		});
	}

	[Fact]
	public void WindowNative_hands_out_a_stable_distinct_handle_that_maps_back_to_the_window()
	{
		Run(() =>
		{
			var one = NewWindow();
			var two = NewWindow();
			IntPtr h1 = WindowNative.GetWindowHandle(one);
			Assert.NotEqual(IntPtr.Zero, h1);
			Assert.Equal(h1, WindowNative.GetWindowHandle(one));
			Assert.NotEqual(h1, WindowNative.GetWindowHandle(two));

			var id = Win32Interop.GetWindowIdFromWindow(h1);
			Assert.Equal(id, one.AppWindow.Id);
			Assert.Equal(h1, Win32Interop.GetWindowFromWindowId(id));
			Assert.Same(one.AppWindow, AppWindow.GetFromWindowId(id));
			Assert.Equal(IntPtr.Zero, Win32Interop.GetWindowFromWindowId(new WindowId(7)));
			Assert.Throws<ArgumentNullException>(() => WindowNative.GetWindowHandle(null!));
			Assert.Throws<ArgumentException>(() => WindowNative.GetWindowHandle(new object()));
		});
	}

	[Fact]
	public void SystemBackdrop_paints_a_flat_fallback_for_the_theme_and_null_restores_the_theme_surface()
	{
		Run(() =>
		{
			var window = NewWindow();
			var surface = ((WpfMedia.SolidColorBrush)window.Peer.Background!).Color;
			window.SystemBackdrop = new MicaBackdrop();
			Assert.Equal(WpfMedia.Color.FromRgb(0xF3, 0xF3, 0xF3), ((WpfMedia.SolidColorBrush)window.Peer.Background!).Color);
			window.SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };
			Assert.Equal(WpfMedia.Color.FromRgb(0xE9, 0xE9, 0xE9), ((WpfMedia.SolidColorBrush)window.Peer.Background!).Color);
			window.SystemBackdrop = new DesktopAcrylicBackdrop();
			Assert.NotNull(window.Peer.Background);
			window.SystemBackdrop = null!;
			Assert.Equal(surface, ((WpfMedia.SolidColorBrush)window.Peer.Background!).Color);
		});
	}
}
