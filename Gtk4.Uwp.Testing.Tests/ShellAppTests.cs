using System;
using System.IO;
using System.Linq;
using Gtk4.Uwp.Testing;
using ShellApp.Views;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Storage;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.Uwp.Testing.Tests;

/// <summary>
/// The Template Studio style shell (<c>Gtk4.UwpShellSample</c>): navigation, back, theme, and a suspension that ends
/// the app followed by a relaunch of the terminated app in the same process.
/// </summary>
public class ShellAppTests : UwpUiTest
{
	const string ThemeKey = "AppTheme";
	const string NavigationKey = "NavigationState";
	const string SelectedItemKey = "SelectedItemId";

	public ShellAppTests() : base(StartFresh())
	{
	}

	static Type AppType => Type.GetType("ShellApp.App, ShellApp", throwOnError: true)!;

	static UwpAppHost StartFresh()
	{
		// Each test has its own execution state marker, the file the layer writes when a run ends.
		ExecutionStateStore.PathOverride = Path.Combine(Path.GetTempPath(), "gtk4-shell-" + Guid.NewGuid().ToString("N"), "state.txt");
		ResetState();
		return UwpAppHost.Start(AppType);
	}

	static void ResetState() => ApplicationData.Current.LocalSettings.Values.Clear();

	public override void Dispose()
	{
		try { base.Dispose(); }
		finally { ResetState(); }
	}

	static Frame ContentFrame(UwpAppHost app) =>
		app.Invoke(() => ((ShellApp.ShellPage)((Frame)app.Window.Content).Content).ContentFrame);

	static Type? CurrentPage(UwpAppHost app) => app.Invoke(() => ContentFrame(app).CurrentSourcePageType);

	void Navigate(string item, Type page)
	{
		App.Find(By.AutomationId(item)).Select();
		App.WaitUntil(() => CurrentPage(App) == page, description: "navigation to " + page.Name);
	}

	[UwpUiFact]
	public void The_shell_starts_on_the_home_page()
	{
		Assert.Equal(typeof(HomePage), CurrentPage(App));
		Assert.Equal("5 items available", App.Find(By.AutomationId("ItemCountText")).Current.Name);
		Assert.Equal(AppViewBackButtonVisibility.Collapsed,
			App.Invoke(() => SystemNavigationManager.GetForCurrentView().AppViewBackButtonVisibility));
	}

	[UwpUiFact]
	public void The_navigation_view_navigates_between_the_pages()
	{
		Navigate("ItemsItem", typeof(MasterDetailPage));
		Navigate("HomeItem", typeof(HomePage));
		var nav = App.Invoke(() => ContentFrame(App).BackStackDepth);
		Assert.Equal(2, nav);
	}

	[UwpUiFact]
	public void Selecting_a_list_item_shows_its_bound_detail()
	{
		Navigate("ItemsItem", typeof(MasterDetailPage));
		Assert.Equal(5, App.FindAll(By.Type<ListViewItem>()).Length);
		App.Find(By.AllOf(By.Type<ListViewItem>(), By.Name("Charlie"))).Select();
		App.WaitUntil(() => App.Find(By.AutomationId("DetailTitle")).Current.Name == "Charlie", description: "the detail");
		Assert.Equal("Details of item Charlie (number 3).", App.Find(By.AutomationId("DetailText")).Current.Name);
	}

	[UwpUiFact]
	public void The_system_back_request_goes_back_through_the_history()
	{
		Navigate("ItemsItem", typeof(MasterDetailPage));
		Assert.Equal(AppViewBackButtonVisibility.Visible,
			App.Invoke(() => SystemNavigationManager.GetForCurrentView().AppViewBackButtonVisibility));

		App.Invoke(() => SystemNavigationManager.GetForCurrentView().RaiseBackRequested());
		App.WaitUntil(() => CurrentPage(App) == typeof(HomePage), description: "back to home");
		Assert.Equal(AppViewBackButtonVisibility.Collapsed,
			App.Invoke(() => SystemNavigationManager.GetForCurrentView().AppViewBackButtonVisibility));
		// The menu selection follows the page.
		Assert.True(App.Invoke(() => ((NavigationView)((ShellApp.ShellPage)((Frame)App.Window.Content).Content).Content)
			.SelectedItem is NavigationViewItem item && (string)item.Content == "Home"));
	}

	[UwpUiFact]
	public void The_settings_item_opens_the_settings_page()
	{
		App.Invoke(() =>
		{
			var nav = (NavigationView)((ShellApp.ShellPage)((Frame)App.Window.Content).Content).Content;
			nav.SelectedItem = nav.SettingsItem;
		});
		App.WaitUntil(() => CurrentPage(App) == typeof(SettingsPage), description: "the settings page");
		Assert.Equal(ElementTheme.Default, App.Invoke(() => ((FrameworkElement)App.Window.Content).RequestedTheme));
		Assert.True(IsSelected(App.Find(By.AutomationId("DefaultRadio"))));
	}

	[UwpUiFact]
	public void Changing_the_theme_applies_it_to_the_root_and_persists_it()
	{
		OpenSettings();
		App.Find(By.AutomationId("DarkRadio")).Select();
		App.WaitUntil(() => App.Invoke(() => ((FrameworkElement)App.Window.Content).ActualTheme) == ElementTheme.Dark,
			description: "the dark theme");
		Assert.Equal("Dark", ApplicationData.Current.LocalSettings.Values[ThemeKey]);

		App.Find(By.AutomationId("LightRadio")).Select();
		App.WaitUntil(() => App.Invoke(() => ((FrameworkElement)App.Window.Content).ActualTheme) == ElementTheme.Light,
			description: "the light theme");
		Assert.Equal("Light", ApplicationData.Current.LocalSettings.Values[ThemeKey]);

		App.Find(By.AutomationId("DefaultRadio")).Select();
		App.WaitUntil(() => App.Invoke(() => ((FrameworkElement)App.Window.Content).RequestedTheme) == ElementTheme.Default,
			description: "the default theme");
		Assert.Equal("Default", ApplicationData.Current.LocalSettings.Values[ThemeKey]);
	}

	[UwpUiFact]
	public void The_about_section_shows_the_package_information()
	{
		OpenSettings();
		var package = Package.Current;
		Assert.Equal(package.DisplayName, App.Find(By.AutomationId("AboutName")).Current.Name);
		var v = package.Id.Version;
		Assert.Equal($"Version {v.Major}.{v.Minor}.{v.Build}.{v.Revision}", App.Find(By.AutomationId("AboutVersion")).Current.Name);
		Assert.Equal(package.PublisherDisplayName, App.Find(By.AutomationId("AboutPublisher")).Current.Name);
	}

	[UwpUiFact]
	public void A_saved_theme_is_applied_when_the_app_starts()
	{
		ApplicationData.Current.LocalSettings.Values[ThemeKey] = "Dark";
		using var second = RestartAfter(close: true);
		Assert.Equal(ElementTheme.Dark, second.Invoke(() => ((FrameworkElement)second.Window.Content).RequestedTheme));
	}

	[UwpUiFact]
	public void Closing_the_last_window_suspends_the_app_and_saves_its_state()
	{
		Navigate("ItemsItem", typeof(MasterDetailPage));
		App.Find(By.AllOf(By.Type<ListViewItem>(), By.Name("Delta"))).Select();
		App.WaitUntil(() => App.Find(By.AutomationId("DetailTitle")).Current.Name == "Delta", description: "the selection");

		App.Invoke(() => App.Window.Close());

		var values = ApplicationData.Current.LocalSettings.Values;
		Assert.IsType<string>(values[NavigationKey]);
		Assert.Equal(4, values[SelectedItemKey]);
	}

	[UwpUiFact]
	public void A_terminated_app_restores_its_page_history_and_selection_on_relaunch()
	{
		Navigate("ItemsItem", typeof(MasterDetailPage));
		App.Find(By.AllOf(By.Type<ListViewItem>(), By.Name("Bravo"))).Select();
		App.WaitUntil(() => App.Find(By.AutomationId("DetailTitle")).Current.Name == "Bravo", description: "the selection");

		using var second = RestartAfter(close: false);

		Assert.Equal("Terminated", RecordedEndState);
		Assert.Equal(typeof(MasterDetailPage), CurrentPage(second));
		Assert.Equal(1, second.Invoke(() => ContentFrame(second).BackStackDepth));
		second.WaitUntil(() => second.Find(By.AutomationId("DetailTitle")).Current.Name == "Bravo",
			description: "the restored selection");
		Assert.True(second.Invoke(() => ContentFrame(second).CanGoBack));
		second.Invoke(() => SystemNavigationManager.GetForCurrentView().RaiseBackRequested());
		second.WaitUntil(() => CurrentPage(second) == typeof(HomePage), description: "back after the restore");
	}

	[UwpUiFact]
	public void The_selection_of_the_list_page_survives_a_suspension_taken_on_another_page()
	{
		Navigate("ItemsItem", typeof(MasterDetailPage));
		App.Find(By.AllOf(By.Type<ListViewItem>(), By.Name("Delta"))).Select();
		App.WaitUntil(() => App.Find(By.AutomationId("DetailTitle")).Current.Name == "Delta", description: "the selection");
		OpenSettings();

		using var second = RestartAfter(close: false);

		Assert.Equal(typeof(SettingsPage), CurrentPage(second));
		second.Invoke(() => SystemNavigationManager.GetForCurrentView().RaiseBackRequested());
		second.WaitUntil(() => CurrentPage(second) == typeof(MasterDetailPage), description: "back to the list");
		second.WaitUntil(() => second.Find(By.AutomationId("DetailTitle")).Current.Name == "Delta",
			description: "the restored selection");
	}

	[UwpUiFact]
	public void A_closed_app_does_not_restore_its_selection()
	{
		Navigate("ItemsItem", typeof(MasterDetailPage));
		App.Find(By.AllOf(By.Type<ListViewItem>(), By.Name("Delta"))).Select();
		App.WaitUntil(() => App.Find(By.AutomationId("DetailTitle")).Current.Name == "Delta", description: "the selection");

		using var second = RestartAfter(close: true);
		Assert.Equal("ClosedByUser", RecordedEndState);
		Assert.Equal(typeof(HomePage), CurrentPage(second));
		second.Find(By.AutomationId("ItemsItem")).Select();
		second.WaitUntil(() => CurrentPage(second) == typeof(MasterDetailPage), description: "the list page");
		Assert.Equal(0, second.Invoke(() => ((MasterDetailPage)ContentFrame(second).Content).SelectedItemId));
	}

	[UwpUiFact]
	public void A_relaunch_that_was_not_terminated_starts_on_the_home_page()
	{
		Navigate("ItemsItem", typeof(MasterDetailPage));

		using var second = RestartAfter(close: true);

		Assert.Equal("ClosedByUser", RecordedEndState);
		Assert.Equal(typeof(HomePage), CurrentPage(second));
		Assert.Equal(0, second.Invoke(() => ContentFrame(second).BackStackDepth));
	}

	[UwpUiFact]
	public void The_theme_and_page_survive_a_terminated_relaunch_together()
	{
		OpenSettings();
		App.Find(By.AutomationId("LightRadio")).Select();
		App.WaitUntil(() => ApplicationData.Current.LocalSettings.Values[ThemeKey] as string == "Light",
			description: "the saved theme");

		using var second = RestartAfter(close: false);

		Assert.Equal(typeof(SettingsPage), CurrentPage(second));
		Assert.Equal(ElementTheme.Light, second.Invoke(() => ((FrameworkElement)second.Window.Content).RequestedTheme));
		second.WaitUntil(() => IsSelected(second.Find(By.AutomationId("LightRadio"))),
			description: "the radio button of the saved theme");
	}

	static bool IsSelected(System.Windows.Automation.AutomationElement element) =>
		((System.Windows.Automation.SelectionItemPattern)element.GetCurrentPattern(
			System.Windows.Automation.SelectionItemPattern.Pattern)).Current.IsSelected;

	void OpenSettings()
	{
		App.Invoke(() =>
		{
			var nav = (NavigationView)((ShellApp.ShellPage)((Frame)App.Window.Content).Content).Content;
			nav.SelectedItem = nav.SettingsItem;
		});
		App.WaitUntil(() => CurrentPage(App) == typeof(SettingsPage), description: "the settings page");
	}

	string RecordedEndState { get; set; } = "";

	// Ends the app (the last window closed: ClosedByUser, or the session end: Terminated) and starts it again; the
	// layer records the end state and the next launch reads it as PreviousExecutionState.
	UwpAppHost RestartAfter(bool close)
	{
		App.Invoke(() =>
		{
			if (close)
				App.Window.Close();
			else
				App.Application.EndSession();
		});
		App.Dispose();
		RecordedEndState = File.ReadAllText(ExecutionStateStore.PathOverride!);
		return UwpAppHost.Start(AppType);
	}
}
