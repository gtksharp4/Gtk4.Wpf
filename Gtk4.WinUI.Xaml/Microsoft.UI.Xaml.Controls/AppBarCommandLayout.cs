using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>What the command bar needs of the buttons it hosts (AppBarButton and AppBarToggleButton).</summary>
sealed class AppBarCommandRef
{
	readonly AppBarButton? _button;
	readonly AppBarToggleButton? _toggle;

	AppBarCommandRef(AppBarButton? button, AppBarToggleButton? toggle)
	{
		_button = button;
		_toggle = toggle;
	}

	public static AppBarCommandRef? Of(object? element) => element switch
	{
		AppBarButton button => new AppBarCommandRef(button, null),
		AppBarToggleButton toggle => new AppBarCommandRef(null, toggle),
		_ => null,
	};

	public CommandBarDefaultLabelPosition BarLabelPosition
	{
		set
		{
			if (_button != null) _button.BarLabelPosition = value;
			else _toggle!.BarLabelPosition = value;
		}
	}

	public void SetInOverflow(bool value)
	{
		if (_button != null) _button.SetInOverflow(value);
		else _toggle!.SetInOverflow(value);
	}

	public void Rebuild()
	{
		if (_button != null) _button.Rebuild();
		else _toggle!.Rebuild();
	}

	public void AddClick(RoutedEventHandler handler)
	{
		if (_button != null) _button.Click += handler;
		else _toggle!.Click += handler;
	}

	public void RemoveClick(RoutedEventHandler handler)
	{
		if (_button != null) _button.Click -= handler;
		else _toggle!.Click -= handler;
	}
}

/// <summary>The content of a command bar button: icon over label in the bar, a menu row in the overflow.</summary>
static class AppBarCommandLayout
{
	public static bool LabelVisible(
		string label, bool compact, CommandBarLabelPosition position, CommandBarDefaultLabelPosition barPosition) =>
		!compact && label.Length > 0
		&& (position == CommandBarLabelPosition.Default && barPosition != CommandBarDefaultLabelPosition.Collapsed);

	public static void Rebuild(
		ButtonBase button, string label, IconElement? icon, bool compact, bool inOverflow, bool labelVisible,
		CommandBarDefaultLabelPosition barPosition, string acceleratorOverride, bool? check)
	{
		var peer = (WpfC.Control)button.Peer;
		peer.BorderThickness = new Wpf.Thickness(0);
		peer.Background = global::System.Windows.Media.Brushes.Transparent;
		var iconPeer = icon?.Peer;
		if (iconPeer?.Parent is WpfC.Panel old)
			old.Children.Remove(iconPeer);
		if (inOverflow)
		{
			var row = MenuRow.NewGrid();
			MenuRow.AddIcon(row, icon);
			MenuRow.AddText(row, label);
			string accelerator = acceleratorOverride;
			if (accelerator.Length == 0)
				foreach (var a in button.KeyboardAccelerators)
				{
					accelerator = AcceleratorFormat.Format(a);
					break;
				}
			if (accelerator.Length > 0)
			{
				var accel = new WpfC.TextBlock { Text = accelerator, Opacity = 0.7 };
				WpfC.Grid.SetColumn(accel, 2);
				row.Children.Add(accel);
			}
			if (check == true)
			{
				// A checked toggle shows a check mark in the icon column, in place of the icon.
				var mark = new WpfC.TextBlock
				{
					Text = "\u2713", HorizontalAlignment = Wpf.HorizontalAlignment.Left,
					VerticalAlignment = Wpf.VerticalAlignment.Center,
				};
				if (iconPeer != null)
					row.Children.Remove(iconPeer);
				row.Children.Add(mark);
			}
			peer.HorizontalContentAlignment = Wpf.HorizontalAlignment.Stretch;
			peer.Padding = new Wpf.Thickness(8, 7, 8, 7);
			((WpfC.ContentControl)peer).Content = row;
			return;
		}
		bool right = barPosition == CommandBarDefaultLabelPosition.Right;
		var stack = new WpfC.StackPanel
		{
			Orientation = right ? WpfC.Orientation.Horizontal : WpfC.Orientation.Vertical,
			HorizontalAlignment = Wpf.HorizontalAlignment.Center,
		};
		if (iconPeer != null)
		{
			iconPeer.HorizontalAlignment = Wpf.HorizontalAlignment.Center;
			stack.Children.Add(iconPeer);
		}
		if (labelVisible)
			stack.Children.Add(new WpfC.TextBlock
			{
				Text = label,
				FontSize = 12,
				HorizontalAlignment = Wpf.HorizontalAlignment.Center,
				Margin = right ? new Wpf.Thickness(8, 0, 0, 0) : new Wpf.Thickness(0, 2, 0, 0),
			});
		peer.Padding = new Wpf.Thickness(10, 4, 10, 4);
		peer.MinWidth = compact || !labelVisible ? 40 : 68;
		((WpfC.ContentControl)peer).Content = stack;
	}
}
