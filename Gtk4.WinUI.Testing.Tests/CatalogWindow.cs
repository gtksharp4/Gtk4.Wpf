using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace Gtk4.WinUI.Testing.Tests;

/// <summary>
/// A page of the controls the driver drives: a NavigationView with a ListView and a button that opens a
/// ContentDialog, then text, toggle, range, combo and expander controls. Built in code, as a generated
/// InitializeComponent would.
/// </summary>
public sealed class CatalogWindow : Window
{
	public CatalogWindow()
	{
		Title = "Catalog";
		Nav = new NavigationView
		{
			Name = "Nav",
			IsSettingsVisible = false,
			IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed,
			PaneDisplayMode = NavigationViewPaneDisplayMode.Left,
			OpenPaneLength = 200,
		};
		Nav.MenuItems.Add(new NavigationViewItem { Name = "HomeItem", Content = "Home", Tag = "home" });
		Nav.MenuItems.Add(new NavigationViewItem { Name = "ListItem", Content = "Items", Tag = "items" });
		Nav.SelectionChanged += (s, e) => Selected = (e.SelectedItem as NavigationViewItem)?.Tag as string;

		Items = new ListView { Name = "FruitList" };
		foreach (var fruit in new[] { "Apple", "Banana", "Cherry" })
			Items.Items.Add(fruit);
		Items.SelectionChanged += (s, e) => SelectedFruit = Items.SelectedItem as string;

		OpenDialog = new Button { Name = "OpenDialogButton", Content = "Open dialog" };
		OpenDialog.Click += async (s, e) => DialogResult = await ShowDialog();

		NameBox = new TextBox { Name = "NameBox", Header = "Name", PlaceholderText = "Your name" };
		AgreeBox = new CheckBox { Name = "AgreeBox", Content = "I agree" };
		Switch = new ToggleSwitch { Name = "NotifySwitch" };
		AutomationProperties.SetName(Switch, "Notifications");
		Volume = new Slider { Name = "VolumeSlider", Minimum = 0, Maximum = 100, Value = 10 };
		Combo = new ComboBox { Name = "SizeCombo" };
		foreach (var size in new[] { "Small", "Medium", "Large" })
			Combo.Items.Add(size);
		Details = new Expander { Name = "DetailsExpander", Header = "Details", Content = new TextBlock { Text = "More" } };
		Status = new TextBlock { Name = "StatusText", Text = "Ready" };

		var stack = new StackPanel { Spacing = 8, Margin = new Thickness(12) };
		stack.Children.Add(Status);
		stack.Children.Add(Items);
		stack.Children.Add(OpenDialog);
		stack.Children.Add(NameBox);
		stack.Children.Add(AgreeBox);
		stack.Children.Add(Switch);
		stack.Children.Add(Volume);
		stack.Children.Add(Combo);
		stack.Children.Add(Details);
		Scroller = new ScrollViewer { Name = "PageScroller", Content = stack };
		Nav.Content = Scroller;
		Content = Nav;
	}

	public NavigationView Nav { get; }

	public ListView Items { get; }

	public Button OpenDialog { get; }

	public TextBox NameBox { get; }

	public CheckBox AgreeBox { get; }

	public ToggleSwitch Switch { get; }

	public Slider Volume { get; }

	public ComboBox Combo { get; }

	public Expander Details { get; }

	public TextBlock Status { get; }

	public ScrollViewer Scroller { get; }

	public string? Selected { get; private set; }

	public string? SelectedFruit { get; private set; }

	public ContentDialogResult? DialogResult { get; private set; }

	Task<ContentDialogResult> ShowDialog()
	{
		var dialog = new ContentDialog
		{
			XamlRoot = Content.XamlRoot,
			Title = "Delete file?",
			Content = new TextBlock { Text = "This cannot be undone." },
			PrimaryButtonText = "Delete",
			CloseButtonText = "Cancel",
		};
		return dialog.ShowAsync().AsTask();
	}
}
