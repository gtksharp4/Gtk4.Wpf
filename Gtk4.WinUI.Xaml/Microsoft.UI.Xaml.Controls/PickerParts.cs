using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The header and description rows the pickers show above and below their field.</summary>
sealed class PickerText
{
	public readonly ContentPresenter Presenter = new ContentPresenter { Visibility = Visibility.Collapsed };

	public void Set(object? content, DataTemplate? template)
	{
		Presenter.ContentTemplate = template!;
		Presenter.Content = content!;
		Presenter.Visibility = content == null ? Visibility.Collapsed : Visibility.Visible;
	}
}

/// <summary>
/// The drop-down of a date or time picker: a popup under the field with one list per column and accept and
/// dismiss buttons. The lists scroll but do not loop.
/// </summary>
sealed class PickerPopup
{
	public readonly Popup Popup = new Popup { IsLightDismissEnabled = true, DesiredPlacement = PopupPlacementMode.Bottom };
	public readonly Border Chrome = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8) };
	public readonly Grid Columns = new Grid();
	public readonly Button Accept = new Button { Content = "\u2713", HorizontalAlignment = HorizontalAlignment.Stretch };
	public readonly Button Dismiss = new Button { Content = "\u2715", HorizontalAlignment = HorizontalAlignment.Stretch };
	readonly List<ListView> _lists = new List<ListView>();
	readonly FrameworkElement _owner;

	public PickerPopup(FrameworkElement owner, FrameworkElement placementTarget)
	{
		_owner = owner;
		Popup.PlacementTarget = placementTarget;
		var layout = new Grid();
		layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		var buttons = new Grid();
		buttons.ColumnDefinitions.Add(new ColumnDefinition());
		buttons.ColumnDefinitions.Add(new ColumnDefinition());
		Grid.SetColumn(Dismiss, 1);
		buttons.Children.Add(Accept);
		buttons.Children.Add(Dismiss);
		Grid.SetRow(buttons, 1);
		layout.Children.Add(Columns);
		layout.Children.Add(buttons);
		Chrome.Child = layout;
		Popup.Child = Chrome;
		Accept.Click += (s, e) =>
		{
			Close();
			Accepted?.Invoke();
		};
		Dismiss.Click += (s, e) => Close();
	}

	public event Action? Accepted;

	public IReadOnlyList<ListView> Lists => _lists;

	public bool IsOpen => Popup.IsOpen;

	public ListView AddColumn(IEnumerable<string> values, int selected, double width = 88)
	{
		var list = new ListView { Width = width, Height = 220, SelectionMode = ListViewSelectionMode.Single };
		foreach (var value in values)
			list.Items.Add(value);
		Columns.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(list, _lists.Count);
		Columns.Children.Add(list);
		_lists.Add(list);
		Select(list, selected);
		return list;
	}

	public static void Select(ListView list, int index)
	{
		if (index < 0 || index >= list.Items.Count)
			return;
		list.SelectedIndex = index;
		list.ScrollIntoView(list.Items[index], ScrollIntoViewAlignment.Leading);
	}

	public void ClearColumns()
	{
		Columns.Children.Clear();
		Columns.ColumnDefinitions.Clear();
		_lists.Clear();
	}

	public void Open()
	{
		Chrome.Background = FluentBrush.Get(_owner, "SolidBackgroundFillColorSecondaryBrush");
		Chrome.BorderBrush = FluentBrush.Get(_owner, "SurfaceStrokeColorFlyoutBrush");
		try
		{
			Popup.IsOpen = true;
		}
		catch (InvalidOperationException)
		{
			Popup.IsOpen = false;
			throw;
		}
	}

	public void Close() => Popup.IsOpen = false;
}
