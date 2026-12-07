using System;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Controls;

namespace Gtk4.Uwp.Testing.Tests;

/// <summary>
/// A page of the controls the driver drives: a ListView, a button that opens a ContentDialog, then text, toggle,
/// range and combo controls. Built in code, as a generated InitializeComponent would.
/// </summary>
public sealed class CatalogPage : Page
{
	public CatalogPage()
	{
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
		Scroller = new ScrollViewer { Name = "PageScroller", Content = stack };
		Content = Scroller;
	}

	public ListView Items { get; }

	public Button OpenDialog { get; }

	public TextBox NameBox { get; }

	public CheckBox AgreeBox { get; }

	public ToggleSwitch Switch { get; }

	public Slider Volume { get; }

	public ComboBox Combo { get; }

	public TextBlock Status { get; }

	public ScrollViewer Scroller { get; }

	public string? SelectedFruit { get; set; }

	public ContentDialogResult? DialogResult { get; set; }

	Task<ContentDialogResult> ShowDialog()
	{
		var dialog = new ContentDialog
		{
			Title = "Delete file?",
			Content = new TextBlock { Text = "This cannot be undone." },
			PrimaryButtonText = "Delete",
			CloseButtonText = "Cancel",
		};
		return dialog.ShowAsync().AsTask();
	}
}
