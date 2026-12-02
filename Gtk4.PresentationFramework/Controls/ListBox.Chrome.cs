using System.Collections.Generic;

namespace System.Windows.Controls;

/// <summary>
/// The item look of WPF's Aero2 ListBoxItem (ListView and the other list-box derivatives inherit it): the hovered
/// item is a light blue wash, the selected one a stronger blue wash while the control has keyboard focus within and
/// a gray one without it (Selector.IsSelectionActive), each with a 1px border of its own color. The text keeps its
/// color.
/// </summary>
/// <remarks>
/// The rules sit in a provider below the element appearance CSS (priority 600), so an explicit item Background,
/// BorderBrush or Foreground (an ItemContainerStyle setter) still wins over them, as a style value wins over the
/// theme trigger in WPF. The selected state is GTK's own row state, so every selection path (a click, SelectedItem,
/// SelectedIndex, a binding, SelectAll) is covered; only the active class follows the managed keyboard focus.
/// </remarks>
public partial class ListBox
{
	internal const string ChromeClass = "wpf-listbox";
	internal const string ActiveClass = "wpf-listbox-active";

	// Aero2 ListBoxItem brushes: MouseOver #1F26A0DA / #A826A0DA, SelectedActive #3D26A0DA / #FF26A0DA,
	// SelectedInactive #3DDADADA / #FFDADADA (alpha first).
	static readonly Lazy<Gtk.CssProvider> _chrome = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			$"list.{ChromeClass} > row {{ border: 1px solid transparent; }}\n"
			+ $"list.{ChromeClass} > row:hover {{ background-color: rgba(38, 160, 218, 0.122); background-image: none; "
			+ "border-color: rgba(38, 160, 218, 0.659); }\n"
			+ $"list.{ChromeClass} > row:selected {{ background-color: rgba(218, 218, 218, 0.239); "
			+ "background-image: none; border-color: #DADADA; color: inherit; }\n"
			+ $"list.{ChromeClass}.{ActiveClass} > row:selected {{ background-color: rgba(38, 160, 218, 0.239); "
			+ "border-color: #26A0DA; }\n");
		Gtk.StyleContext.AddProviderForDisplay(Gdk.Display.Default!, provider, 590);
		return provider;
	});

	void AttachChrome(Gtk.ListBox list)
	{
		_ = _chrome.Value; // display-wide: a widget's provider reaches only its own CSS node, not the rows
		list.AddCssClass(ChromeClass);
		IsKeyboardFocusWithinChanged += (s, e) => SyncChromeActive();
		SyncChromeActive();
	}

	void SyncChromeActive()
	{
		if (_gtkListBox == null) return;
		bool active = IsKeyboardFocusWithin;
		if (_gtkListBox.HasCssClass(ActiveClass) == active) return;
		if (active) _gtkListBox.AddCssClass(ActiveClass);
		else _gtkListBox.RemoveCssClass(ActiveClass);
	}

	// ListBoxItem.IsSelected follows the selection, so item styles and triggers on it work as in WPF.
	void SyncItemSelection()
	{
		var selected = new HashSet<object?>(_selectedItems);
		for (int i = 0; i < _containers.Count && i < Items.Count; i++)
		{
			bool on = selected.Contains(Items[i]);
			if (_containers[i].IsSelected != on) _containers[i].IsSelected = on;
		}
	}

	// A selection made before the rows existed (SelectedIndex in XAML, a binding) or kept over a rebuild is shown
	// once the rows are there.
	void ShowSelectionOnRows()
	{
		if (_gtkListBox == null || _selectedItems.Count == 0) return;
		var selected = new HashSet<object?>(_selectedItems);
		_updating = true;
		try
		{
			for (int i = 0; i < _containers.Count && i < Items.Count; i++)
				if (selected.Contains(Items[i]) && _containers[i].Row is { } row) _gtkListBox.SelectRow(row);
		}
		finally { _updating = false; }
		SyncItemSelection();
	}

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		var widget = base.CreateWidget();
		ShowSelectionOnRows();
		return widget;
	}

	internal override void OnItemsRebuildCompleted()
	{
		base.OnItemsRebuildCompleted();
		ShowSelectionOnRows();
	}

	/// <inheritdoc/>
	protected override void OnSelectionChanged(SelectionChangedEventArgs e)
	{
		SyncItemSelection();
		base.OnSelectionChanged(e);
	}
}
