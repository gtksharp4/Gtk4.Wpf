// One page per census control, built in code. The same file is compiled into the real WinUI 3 reference app
// (docs/winui/reference/app, Windows App SDK 2.7.0) and into Gtk4.WinUI.Tests, so the captured reference and the
// layer render exactly the same tree. Use only API that both implement.
using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace ReferenceApp;

public sealed class ReferencePage
{
	public const double Width = 400;
	public const double Height = 300;

	public static readonly string[] Names =
	{
		"button", "togglebutton", "checkbox", "radiobutton", "textbox", "combobox", "slider", "toggleswitch",
		"progressbar", "listview", "navigationview", "infobar",
	};

	public Grid Root { get; init; } = null!;

	/// <summary>The controls of the page by AutomationId, in tree order.</summary>
	public List<KeyValuePair<string, FrameworkElement>> Controls { get; } = new();

	public static ReferencePage Build(string name, ElementTheme theme)
	{
		var page = new ReferencePage
		{
			Root = new Grid
			{
				Width = Width,
				Height = Height,
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
				RequestedTheme = theme,
				// The value of ApplicationPageBackgroundThemeBrush: a bare Grid has no theme-dependent background.
				Background = new SolidColorBrush(theme == ElementTheme.Dark
					? Windows.UI.Color.FromArgb(255, 0x20, 0x20, 0x20) : Windows.UI.Color.FromArgb(255, 0xF3, 0xF3, 0xF3)),
			},
		};
		if (name == "navigationview")
		{
			page.Root.Children.Add(page.Track("NavigationView", NavigationView()));
			return page;
		}

		var panel = new StackPanel { Spacing = 12, Margin = new Thickness(20) };
		foreach (var control in Content(name, page))
		{
			panel.Children.Add(control);
		}

		page.Root.Children.Add(panel);
		return page;
	}

	T Track<T>(string id, T element) where T : FrameworkElement
	{
		AutomationProperties.SetAutomationId(element, id);
		Controls.Add(new KeyValuePair<string, FrameworkElement>(id, element));
		return element;
	}

	static IEnumerable<FrameworkElement> Content(string name, ReferencePage p)
	{
		switch (name)
		{
			case "button":
				yield return p.Track("Normal", new Button { Content = "Button" });
				yield return p.Track("Disabled", new Button { Content = "Disabled", IsEnabled = false });
				break;
			case "togglebutton":
				yield return p.Track("Unchecked", new ToggleButton { Content = "Toggle" });
				yield return p.Track("Checked", new ToggleButton { Content = "Checked", IsChecked = true });
				yield return p.Track("Disabled", new ToggleButton { Content = "Disabled", IsEnabled = false });
				yield return p.Track("DisabledChecked",
					new ToggleButton { Content = "Disabled on", IsChecked = true, IsEnabled = false });
				break;
			case "checkbox":
				yield return p.Track("Unchecked", new CheckBox { Content = "Unchecked" });
				yield return p.Track("Checked", new CheckBox { Content = "Checked", IsChecked = true });
				yield return p.Track("Indeterminate",
					new CheckBox { Content = "Indeterminate", IsThreeState = true, IsChecked = null });
				yield return p.Track("Disabled", new CheckBox { Content = "Disabled", IsEnabled = false });
				yield return p.Track("DisabledChecked",
					new CheckBox { Content = "Disabled checked", IsChecked = true, IsEnabled = false });
				break;
			case "radiobutton":
				yield return p.Track("Unchecked", new RadioButton { Content = "Unchecked", GroupName = "g1" });
				yield return p.Track("Checked", new RadioButton { Content = "Checked", GroupName = "g2", IsChecked = true });
				yield return p.Track("Disabled",
					new RadioButton { Content = "Disabled", GroupName = "g3", IsEnabled = false });
				yield return p.Track("DisabledChecked", new RadioButton
				{
					Content = "Disabled checked", GroupName = "g4", IsChecked = true, IsEnabled = false,
				});
				break;
			case "textbox":
				yield return p.Track("Empty", new TextBox { Width = 240 });
				yield return p.Track("Placeholder", new TextBox { Width = 240, PlaceholderText = "Enter text" });
				yield return p.Track("Text", new TextBox { Width = 240, Text = "Hello" });
				yield return p.Track("Disabled", new TextBox { Width = 240, Text = "Disabled", IsEnabled = false });
				break;
			case "combobox":
				yield return p.Track("Placeholder", Combo(null, true));
				yield return p.Track("Selected", Combo(1, true));
				yield return p.Track("Disabled", Combo(1, false));
				break;
			case "slider":
				yield return p.Track("Value30", new Slider { Width = 240, Minimum = 0, Maximum = 100, Value = 30 });
				yield return p.Track("Disabled",
					new Slider { Width = 240, Minimum = 0, Maximum = 100, Value = 60, IsEnabled = false });
				break;
			case "toggleswitch":
				yield return p.Track("Off", new ToggleSwitch());
				yield return p.Track("On", new ToggleSwitch { IsOn = true });
				yield return p.Track("DisabledOff", new ToggleSwitch { IsEnabled = false });
				yield return p.Track("DisabledOn", new ToggleSwitch { IsOn = true, IsEnabled = false });
				break;
			case "progressbar":
				yield return p.Track("Value40", new ProgressBar { Width = 240, Minimum = 0, Maximum = 100, Value = 40 });
				yield return p.Track("Value0", new ProgressBar { Width = 240, Minimum = 0, Maximum = 100, Value = 0 });
				yield return p.Track("Full", new ProgressBar { Width = 240, Minimum = 0, Maximum = 100, Value = 100 });
				yield return p.Track("Disabled",
					new ProgressBar { Width = 240, Minimum = 0, Maximum = 100, Value = 40, IsEnabled = false });
				break;
			case "listview":
				yield return p.Track("List", List(true));
				yield return p.Track("DisabledList", List(false));
				break;
			case "infobar":
				yield return p.Track("Informational", Info(InfoBarSeverity.Informational));
				yield return p.Track("Success", Info(InfoBarSeverity.Success));
				yield return p.Track("Warning", Info(InfoBarSeverity.Warning));
				yield return p.Track("Error", Info(InfoBarSeverity.Error));
				break;
			default:
				throw new ArgumentException("Unknown page " + name);
		}
	}

	static ComboBox Combo(int? selected, bool enabled)
	{
		var combo = new ComboBox { Width = 200, PlaceholderText = "Pick one", IsEnabled = enabled };
		combo.Items.Add("Alpha");
		combo.Items.Add("Beta");
		combo.Items.Add("Gamma");
		if (selected.HasValue)
		{
			combo.SelectedIndex = selected.Value;
		}

		return combo;
	}

	static ListView List(bool enabled)
	{
		var list = new ListView { Width = 200, Height = 100, IsEnabled = enabled };
		list.Items.Add("Alpha");
		list.Items.Add("Beta");
		list.Items.Add("Gamma");
		list.Items.Add("Delta");
		list.SelectedIndex = 1;
		return list;
	}

	static InfoBar Info(InfoBarSeverity severity) => new InfoBar
	{
		IsOpen = true,
		Severity = severity,
		Title = severity.ToString(),
		Message = "Message text.",
		Width = 360,
	};

	static NavigationView NavigationView()
	{
		var nav = new NavigationView
		{
			PaneDisplayMode = NavigationViewPaneDisplayMode.Left,
			IsPaneOpen = true,
			IsSettingsVisible = false,
			IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed,
			IsPaneToggleButtonVisible = false,
			OpenPaneLength = 200,
			Content = new TextBlock { Text = "Content", Margin = new Thickness(24) },
		};
		nav.MenuItems.Add(new NavigationViewItem { Content = "Home", Icon = new SymbolIcon(Symbol.Home) });
		nav.MenuItems.Add(new NavigationViewItem { Content = "Documents", Icon = new SymbolIcon(Symbol.Document) });
		nav.MenuItems.Add(new NavigationViewItem { Content = "Settings", Icon = new SymbolIcon(Symbol.Setting) });
		nav.SelectedItem = nav.MenuItems[0];
		return nav;
	}
}
