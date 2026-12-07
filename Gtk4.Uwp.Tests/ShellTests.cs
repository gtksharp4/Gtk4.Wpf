using System;
using System.Collections.Generic;
using Gtk4.WinUI.Tests;
using Windows.ApplicationModel.Core;
using Windows.Foundation;
using Windows.Graphics.Display;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.Uwp.Tests;

public sealed class ShellTests : GtkTestBase, IDisposable
{
	public void Dispose() => Run(() => Assert.True(Application.Current == null, "leaked " + Application.Current?.GetType()));

	static Window Show()
	{
		var window = Window.Current;
		window.NoActivate = true;
		window.Content = new Grid { Width = 320, Height = 240 };
		window.Activate();
		return window;
	}

	[Fact]
	public void The_back_button_follows_AppViewBackButtonVisibility_and_raises_BackRequested()
	{
		Run(() =>
		{
			var window = Show();
			try
			{
				var manager = SystemNavigationManager.GetForCurrentView();
				Assert.Same(manager, SystemNavigationManager.GetForCurrentView());
				Assert.Equal(AppViewBackButtonVisibility.Collapsed, manager.AppViewBackButtonVisibility);
				Assert.Null(window.Peer.BackButton);

				var requested = new List<BackRequestedEventArgs>();
				manager.BackRequested += (s, e) => requested.Add(e);
				manager.AppViewBackButtonVisibility = AppViewBackButtonVisibility.Visible;
				var button = window.Peer.BackButton;
				Assert.NotNull(button);
				Assert.True(button!.Sensitive);
				Assert.NotNull(window.Peer.HeaderBarWidget);
				Assert.NotNull(button.Parent);

				// A synthetic click on the GTK button, through the engine: no OS input.
				GLib.Signal.Emit(button, "clicked");
				Assert.Single(requested);

				manager.AppViewBackButtonVisibility = AppViewBackButtonVisibility.Disabled;
				Assert.False(window.Peer.BackButton!.Sensitive);

				manager.AppViewBackButtonVisibility = AppViewBackButtonVisibility.Collapsed;
				Assert.Null(window.Peer.BackButton);
				Assert.Single(requested);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_back_button_stays_first_in_the_header_bar_when_the_icon_is_replaced()
	{
		Run(() =>
		{
			var window = Show();
			try
			{
				SystemNavigationManager.GetForCurrentView().AppViewBackButtonVisibility =
					AppViewBackButtonVisibility.Visible;
				window.Peer.Icon = null;
				var button = window.Peer.BackButton!;
				Assert.IsType<Gtk.Image>(button.NextSibling);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void ApplicationView_title_id_and_orientation()
	{
		Run(() =>
		{
			var window = Show();
			try
			{
				var view = ApplicationView.GetForCurrentView();
				Assert.Same(view, ApplicationView.GetForCurrentView());
				Assert.True(view.Id > 0);
				Assert.Equal(string.Empty, view.Title);
				view.Title = "Inbox";
				Assert.Equal("Inbox", view.Title);
				Assert.Equal("Inbox", window.Peer.Title);
				Assert.Same(view.TitleBar, view.TitleBar);
				Assert.Equal(ApplicationViewOrientation.Landscape, view.Orientation);
				Assert.False(view.IsFullScreenMode);
				Assert.Equal(ApplicationViewBoundsMode.UseVisible, view.DesiredBoundsMode);
				Assert.True(view.SetDesiredBoundsMode(ApplicationViewBoundsMode.UseCoreWindow));
				Assert.Equal(ApplicationViewBoundsMode.UseCoreWindow, view.DesiredBoundsMode);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void TryResizeView_and_SetPreferredMinSize_drive_the_window_and_VisibleBoundsChanged()
	{
		Run(() =>
		{
			ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.PreferredLaunchViewSize;
			ApplicationView.PreferredLaunchViewSize = new Size(400, 300);
			var window = Show();
			ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.Auto;
			try
			{
				var view = ApplicationView.GetForCurrentView();
				Assert.True(Pump(() => window.Bounds.Width > 0));
				int changed = 0;
				view.VisibleBoundsChanged += (s, e) => changed++;
				Assert.False(view.TryResizeView(new Size(0, 100)));
				view.SetPreferredMinSize(new Size(200, 150));
				Assert.Equal(200, window.Peer.MinWidth);
				Assert.Equal(150, window.Peer.MinHeight);
				Assert.True(view.TryResizeView(new Size(520, 420)));
				Assert.True(Pump(() => Math.Abs(window.Bounds.Width - 520) < 1 && Math.Abs(window.Bounds.Height - 420) < 1),
					$"The window is {window.Bounds.Width}x{window.Bounds.Height}.");
				Assert.True(changed > 0);
				Assert.Equal(window.Bounds, view.VisibleBounds);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void TryResizeView_shrinks_a_shown_window()
	{
		Run(() =>
		{
			ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.PreferredLaunchViewSize;
			ApplicationView.PreferredLaunchViewSize = new Size(600, 500);
			var window = Show();
			ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.Auto;
			try
			{
				var view = ApplicationView.GetForCurrentView();
				Assert.True(Pump(() => Math.Abs(window.Bounds.Width - 600) < 1 && Math.Abs(window.Bounds.Height - 500) < 1),
					$"Opened at {window.Bounds.Width}x{window.Bounds.Height}.");
				Assert.True(view.TryResizeView(new Size(420, 340)));
				Assert.True(Pump(() => Math.Abs(window.Bounds.Width - 420) < 1 && Math.Abs(window.Bounds.Height - 340) < 1),
					$"The window is {window.Bounds.Width}x{window.Bounds.Height}.");
				// A request above the preferred minimum is honoured; one below it settles at the minimum.
				view.SetPreferredMinSize(new Size(300, 250));
				Assert.True(view.TryResizeView(new Size(330, 270)));
				Assert.True(Pump(() => Math.Abs(window.Bounds.Width - 330) < 1 && Math.Abs(window.Bounds.Height - 270) < 1),
					$"The window is {window.Bounds.Width}x{window.Bounds.Height}.");
				Assert.True(view.TryResizeView(new Size(200, 150)));
				Assert.True(Pump(() => Math.Abs(window.Bounds.Width - 300) < 1 && Math.Abs(window.Bounds.Height - 250) < 1),
					$"The window is {window.Bounds.Width}x{window.Bounds.Height}.");
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void Full_screen_mode_is_requested_and_left()
	{
		Run(() =>
		{
			var window = Show();
			try
			{
				var view = ApplicationView.GetForCurrentView();
				int visibility = 0;
				window.CoreTitleBar.IsVisibleChanged += (s, e) => visibility++;
				Assert.True(view.TryEnterFullScreenMode());
				Assert.True(view.IsFullScreenMode);
				Assert.False(window.CoreTitleBar.IsVisible);
				Assert.False(view.TryResizeView(new Size(300, 300)));
				view.ExitFullScreenMode();
				Assert.False(view.IsFullScreenMode);
				Assert.True(window.CoreTitleBar.IsVisible);
				Assert.Equal(2, visibility);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void PreferredLaunchViewSize_applies_when_the_window_is_first_shown()
	{
		Run(() =>
		{
			ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.PreferredLaunchViewSize;
			ApplicationView.PreferredLaunchViewSize = new Size(500, 330);
			Window? window = null;
			try
			{
				window = Window.Current;
				window.NoActivate = true;
				window.Content = new Grid();
				window.Activate();
				Assert.True(Pump(() => Math.Abs(window.Bounds.Width - 500) < 1 && Math.Abs(window.Bounds.Height - 330) < 1),
					$"The window is {window.Bounds.Width}x{window.Bounds.Height}.");
			}
			finally
			{
				ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.Auto;
				ApplicationView.PreferredLaunchViewSize = default;
				window?.Close();
			}
		});
	}

	[Fact]
	public void Closing_the_window_raises_Consolidated()
	{
		Run(() =>
		{
			var window = Show();
			var view = ApplicationView.GetForCurrentView();
			ApplicationViewConsolidatedEventArgs? args = null;
			view.Consolidated += (s, e) => args = e;
			window.Close();
			Assert.NotNull(args);
			Assert.True(args!.IsAppInitiated);
			Assert.False(args.IsUserInitiated);
		});
	}

	[Fact]
	public void The_title_bar_colours_become_header_bar_CSS()
	{
		Run(() =>
		{
			var window = Show();
			try
			{
				var bar = ApplicationView.GetForCurrentView().TitleBar;
				Assert.Null(bar.BackgroundColor);
				Assert.Equal(string.Empty, bar.ToCss("w"));
				bar.BackgroundColor = Color.FromArgb(255, 10, 20, 30);
				bar.ForegroundColor = Colors.White;
				bar.ButtonHoverBackgroundColor = Color.FromArgb(128, 1, 2, 3);
				var css = bar.ToCss("w");
				Assert.Contains("window.w headerbar.wpf-caption { background: rgba(10,20,30,1); }", css);
				Assert.Contains("label.wpf-caption-title { color: rgba(255,255,255,1); }", css);
				Assert.Contains("windowcontrols button:hover { background-color: rgba(1,2,3,0.502); }", css);
				Assert.Equal(Colors.White, bar.ForegroundColor);
				bar.BackgroundColor = null;
				Assert.Null(bar.BackgroundColor);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void ExtendViewIntoTitleBar_hosts_the_content_with_caption_buttons_and_SetTitleBar_sets_the_height()
	{
		Run(() =>
		{
			var window = Show();
			try
			{
				var titleBar = window.CoreTitleBar;
				int metrics = 0;
				titleBar.LayoutMetricsChanged += (s, e) => metrics++;
				Assert.False(titleBar.ExtendViewIntoTitleBar);
				Assert.Equal(0, titleBar.SystemOverlayRightInset);
				Assert.Equal(0, titleBar.SystemOverlayLeftInset);
				Assert.Equal(32, titleBar.Height);

				titleBar.ExtendViewIntoTitleBar = true;
				Assert.True(titleBar.ExtendViewIntoTitleBar);
				Assert.Equal(138, titleBar.SystemOverlayRightInset);
				Assert.True(metrics > 0);
				var strip = new Grid { Height = 40 };
				window.Content = new Grid { Children = { strip } };
				window.SetTitleBar(strip);
				Assert.True(Pump(() => strip.Peer.ActualHeight >= 40 && titleBar.Height == 40),
					"The title bar height did not follow the element.");

				titleBar.ExtendViewIntoTitleBar = false;
				Assert.Equal(0, titleBar.SystemOverlayRightInset);
				Assert.Same(window.Content.Peer, window.Peer.Content);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void DisplayInformation_reports_the_scale_and_orientation_of_the_display()
	{
		Run(() =>
		{
			var window = Show();
			try
			{
				var display = DisplayInformation.GetForCurrentView();
				Assert.Same(display, DisplayInformation.GetForCurrentView());
				Assert.True(display.RawPixelsPerViewPixel >= 1);
				Assert.Equal(96 * (float)display.RawPixelsPerViewPixel, display.LogicalDpi);
				Assert.Equal(display.LogicalDpi, display.RawDpiX);
				Assert.Equal((ResolutionScale)(int)Math.Round(display.RawPixelsPerViewPixel * 100), display.ResolutionScale);
				Assert.Equal(DisplayOrientations.Landscape, display.CurrentOrientation);
				Assert.True(display.ScreenWidthInRawPixels >= display.ScreenHeightInRawPixels);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void DisplayInformation_DpiChanged_follows_the_window_scale()
	{
		Run(() =>
		{
			var window = Show();
			try
			{
				int raised = 0;
				DisplayInformation.GetForCurrentView().DpiChanged += (s, e) => raised++;
				window.Peer.NotifyDpiChanged(new System.Windows.DpiScale(1, 1), new System.Windows.DpiScale(2, 2));
				Assert.Equal(1, raised);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void UISettings_colours_follow_the_application_theme()
	{
		Run(() =>
		{
			var settings = new UISettings();
			Assert.Equal(Colors.White, settings.GetColorValue(UIColorType.Background));
			Assert.Equal(Colors.Black, settings.GetColorValue(UIColorType.Foreground));
			Assert.Equal(Color.FromArgb(255, 0, 120, 212), settings.GetColorValue(UIColorType.Accent));
			Assert.Equal(settings.GetColorValue(UIColorType.Accent), settings.UIElementColor(UIElementType.Highlight));
			Assert.Equal(Colors.White, settings.UIElementColor(UIElementType.Window));
			Assert.True(settings.TextScaleFactor >= 1.0);
			Assert.True(settings.DoubleClickTime > 0);
			_ = settings.AnimationsEnabled;
		});
	}

	[Fact]
	public void UISettings_ColorValuesChanged_is_raised_when_the_application_theme_changes()
	{
		Run(() =>
		{
			int raised = 0;
			Exception? failure = null;
			Application.Start(p => new BlankApp
			{
				Launched = app =>
				{
					try
					{
						var settings = new UISettings();
						TypedEventHandler<UISettings, object> handler = (s, e) => raised++;
						settings.ColorValuesChanged += handler;
						app.RequestedTheme = ApplicationTheme.Dark;
						Assert.Equal(1, raised);
						Assert.Equal(Colors.Black, settings.GetColorValue(UIColorType.Background));
						Assert.Equal(Colors.White, settings.GetColorValue(UIColorType.Foreground));
						settings.ColorValuesChanged -= handler;
						app.RequestedTheme = ApplicationTheme.Light;
						Assert.Equal(1, raised);
					}
					catch (Exception e)
					{
						failure = e;
					}
					Window.Current.Close();
				},
			});
			Assert.Null(failure);
			Assert.Equal(1, raised);
		});
	}

	[Fact]
	public void A_close_by_the_user_is_user_initiated()
	{
		Run(() =>
		{
			var window = Show();
			ApplicationViewConsolidatedEventArgs? args = null;
			ApplicationView.GetForCurrentView().Consolidated += (s, e) => args = e;
			window.Peer.Close();
			Assert.NotNull(args);
			Assert.True(args!.IsUserInitiated);
			Assert.False(args.IsAppInitiated);
		});
	}

	[Fact]
	public void A_resize_does_not_pin_the_window_as_a_minimum()
	{
		Run(() =>
		{
			ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.PreferredLaunchViewSize;
			ApplicationView.PreferredLaunchViewSize = new Size(400, 300);
			var window = Show();
			ApplicationView.PreferredLaunchWindowingMode = ApplicationViewWindowingMode.Auto;
			try
			{
				var view = ApplicationView.GetForCurrentView();
				view.SetPreferredMinSize(new Size(200, 150));
				Assert.True(view.TryResizeView(new Size(520, 420)));
				Assert.True(Pump(() => Math.Abs(window.Bounds.Width - 520) < 1), $"W {window.Bounds.Width}x{window.Bounds.Height}");
				var gtk = (Gtk.Window)window.Peer.Widget!;
				gtk.GetSizeRequest(out int w, out int h);
				Assert.Equal(200 - System.Windows.Window.FrameWidth, w);
				Assert.Equal(150 - System.Windows.Window.FrameHeight, h);
				Assert.True(view.TryResizeView(new Size(560, 440)));
				Assert.True(Pump(() => Math.Abs(window.Bounds.Width - 560) < 1 && Math.Abs(window.Bounds.Height - 440) < 1),
					$"The window is {window.Bounds.Width}x{window.Bounds.Height}.");
				gtk.GetSizeRequest(out w, out h);
				Assert.Equal(200 - System.Windows.Window.FrameWidth, w);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void Button_colours_set_after_extending_reach_the_caption_buttons()
	{
		Run(() =>
		{
			var window = Show();
			try
			{
				var core = window.CoreTitleBar;
				core.ExtendViewIntoTitleBar = true;
				var bar = ApplicationView.GetForCurrentView().TitleBar;
				bar.ButtonBackgroundColor = Colors.Red;
				bar.ButtonForegroundColor = Colors.Blue;
				var host = (System.Windows.Controls.Grid)window.Peer.Content!;
				var buttons = (System.Windows.Controls.StackPanel)host.Children[host.Children.Count - 2];
				var first = (System.Windows.Controls.Button)buttons.Children[0];
				Assert.Equal(System.Windows.Media.Colors.Red, ((System.Windows.Media.SolidColorBrush)first.Background!).Color);
				Assert.Equal(System.Windows.Media.Colors.Blue, ((System.Windows.Media.SolidColorBrush)first.Foreground!).Color);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_back_button_stays_reachable_while_the_view_extends_into_the_title_bar()
	{
		Run(() =>
		{
			var window = Show();
			try
			{
				var core = window.CoreTitleBar;
				var manager = SystemNavigationManager.GetForCurrentView();
				int requested = 0, metrics = 0;
				manager.BackRequested += (s, e) => requested++;
				core.ExtendViewIntoTitleBar = true;
				Assert.Equal(0, core.SystemOverlayLeftInset);
				core.LayoutMetricsChanged += (s, e) => metrics++;
				manager.AppViewBackButtonVisibility = AppViewBackButtonVisibility.Visible;
				Assert.True(core.SystemOverlayLeftInset > 0);
				Assert.True(metrics > 0);
				var host = (System.Windows.Controls.Grid)window.Peer.Content!;
				var back = (System.Windows.Controls.Button)host.Children[host.Children.Count - 1];
				Assert.Equal(System.Windows.Visibility.Visible, back.Visibility);
				back.AutomationClick();
				Assert.Equal(1, requested);
				manager.AppViewBackButtonVisibility = AppViewBackButtonVisibility.Collapsed;
				Assert.Equal(0, core.SystemOverlayLeftInset);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_title_and_icon_come_from_the_manifest_when_the_app_sets_none()
	{
		var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "uwp-manifest-" + Guid.NewGuid().ToString("N"));
		System.IO.Directory.CreateDirectory(System.IO.Path.Combine(dir, "Assets"));
		System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "Assets", "Logo.scale-200.png"), Convert.FromBase64String(
			"iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="));
		System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "Package.appxmanifest"),
			"<Package xmlns=\"http://schemas.microsoft.com/appx/manifest/foundation/windows10\">" +
			"<Identity Name=\"Demo.App\" Publisher=\"CN=Demo\" Version=\"1.2.3.0\" />" +
			"<Properties><DisplayName>Demo Title</DisplayName><PublisherDisplayName>Demo</PublisherDisplayName>" +
			"<Logo>Assets/Logo.png</Logo></Properties><Applications><Application Id=\"App\">" +
			"<VisualElements DisplayName=\"Demo Title\" Description=\"A demo\" Square44x44Logo=\"Assets/Logo.png\" />" +
			"</Application></Applications></Package>");
		var identity = new Windows.ApplicationModel.AppIdentity("Demo.App", "CN=Demo", new Version(1, 2, 3, 0), "Demo Title", "Demo")
		{
			Manifest = Windows.ApplicationModel.AppManifest.Load(dir),
		};
		Windows.ApplicationModel.AppIdentity.Override(identity);
		try
		{
			Run(() =>
			{
				var window = Show();
				try
				{
					Assert.Equal("Demo Title", window.Peer.Title);
					Assert.NotNull(window.Peer.Icon);
					Assert.Equal("Demo Title", Windows.ApplicationModel.Package.Current.DisplayName);
					var view = ApplicationView.GetForCurrentView();
					view.Title = "Mine";
					Assert.Equal("Mine", window.Peer.Title);
					view.Title = string.Empty;
					Assert.Equal("Demo Title", window.Peer.Title);
				}
				finally
				{
					window.Close();
				}
			});
		}
		finally
		{
			Windows.ApplicationModel.AppIdentity.Override(null);
			try { System.IO.Directory.Delete(dir, true); } catch (Exception) { }
		}
	}
}
