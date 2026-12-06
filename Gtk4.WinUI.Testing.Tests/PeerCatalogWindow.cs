using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Gtk4.WinUI.Testing.Tests;

/// <summary>A page of controls whose automation peers are the stock peers of their own type.</summary>
public sealed class PeerCatalogWindow : Window
{
	public PeerCatalogWindow()
	{
		Title = "Peers";
		Bold = new AppBarToggleButton { Name = "BoldToggle", Label = "Bold" };
		Save = new SplitButton { Name = "SaveSplit", Content = "Save" };
		Mute = new ToggleSplitButton { Name = "MuteSplit", Content = "Mute" };
		Banner = new InfoBar { Name = "Banner", Title = "Heads up", Message = "Something happened", IsOpen = true };
		Fruits = new ListBox { Name = "FruitBox" };
		foreach (var f in new[] { "Apple", "Banana", "Cherry" })
			Fruits.Items.Add(f);
		Mail = new Pivot { Name = "MailPivot", Title = "Mail" };
		foreach (var h in new[] { "Inbox", "Sent" })
			Mail.Items.Add(new PivotItem { Header = h, Content = new TextBlock { Text = h + " page" } });
		Due = new CalendarDatePicker { Name = "DueDate", Header = "Due" };
		Stars = new RatingControl { Name = "Stars", MaxRating = 5 };
		Spinner = new ProgressRing { Name = "Spinner", IsIndeterminate = false, Maximum = 10, Value = 4 };

		var stack = new StackPanel { Spacing = 6, Margin = new Thickness(12) };
		foreach (var element in new UIElement[] { Bold, Save, Mute, Banner, Fruits, Mail, Due, Stars, Spinner })
			stack.Children.Add(element);
		Content = new ScrollViewer { Content = stack };
	}

	public AppBarToggleButton Bold { get; }

	public SplitButton Save { get; }

	public ToggleSplitButton Mute { get; }

	public InfoBar Banner { get; }

	public ListBox Fruits { get; }

	public Pivot Mail { get; }

	public CalendarDatePicker Due { get; }

	public RatingControl Stars { get; }

	public ProgressRing Spinner { get; }
}
