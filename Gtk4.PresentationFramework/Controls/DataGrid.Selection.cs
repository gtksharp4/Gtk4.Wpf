using System.Collections.Generic;
using System.Text;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>
/// The row selection look of WPF's Aero2 DataGrid (single row, SelectionUnit FullRow): the selected row's cells, its
/// filler and its row header carry a CSS class. While the grid has keyboard focus within, the cells are the
/// system highlight (white text); without it, the inactive highlight (dark text), as WPF's IsSelectionActive.
/// The rules sit in the chrome provider, below the element appearance CSS, so an explicit cell Background or
/// Foreground (a cell style setter) wins over them, as a style value wins over the theme trigger in WPF.
/// </summary>
public partial class DataGrid
{
	internal const string SelectedClass = "wpf-datagrid-selected";
	internal const string SelectedActiveClass = "wpf-datagrid-selected-active";

	// The GTK widgets of each row (cells, filler, row header), parallel to the row containers.
	readonly List<List<Gtk.Widget>> _rowParts = new List<List<Gtk.Widget>>();

	// Selecting a row gives the grid keyboard focus, so the active look shows, as in WPF.
	void WireRowClick(Gtk.Widget widget, object? item, DataGridCell? focusCell)
	{
		var click = new Gtk.GestureClick();
		click.Pressed += (s, e) =>
		{
			if (focusCell == null || !focusCell.Focus()) Focus();
			SelectRow(item);
		};
		widget.AddController(click);
	}

	// Marks the selected item's row (DataGridRow.IsSelected, DataGridCell.IsSelected and the CSS classes) and
	// unmarks the others. Also run after a rebuild and when keyboard focus enters or leaves the grid.
	void SyncSelection()
	{
		if (_rowContainers.Count == 0) return;
		var selected = SelectedItem;
		bool active = IsKeyboardFocusWithin;
		var rows = RowContainers;
		for (int r = 0; r < rows.Count; r++)
		{
			bool on = selected != null && (ReferenceEquals(rows[r].Item, selected) || Equals(rows[r].Item, selected));
			var row = rows[r];
			if (row.IsSelected != on) row.IsSelected = on;
			if (row.Presenter != null)
				foreach (var cell in row.Presenter.Cells)
					if (cell.IsSelected != on) cell.IsSelected = on;
			if (r >= _rowParts.Count) continue;
			foreach (var widget in _rowParts[r])
			{
				SetClass(widget, SelectedClass, on);
				SetClass(widget, SelectedActiveClass, on && active);
			}
		}
	}

	static void SetClass(Gtk.Widget widget, string cssClass, bool on)
	{
		if (widget.HasCssClass(cssClass) == on) return;
		if (on) widget.AddCssClass(cssClass);
		else widget.RemoveCssClass(cssClass);
	}

	static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

	// Measured against WPF's Aero2 rendering with the grid unfocused: the whole row (cells and filler) is #F0F0F0 with
	// the grid lines unchanged and the row header #DCEEF7. The active colors are the Aero2 DataGridCell trigger's
	// Highlight / HighlightText.
	static void AppendSelection(StringBuilder css)
	{
		string inactive = Hex(SystemColors.InactiveSelectionHighlightColor);
		string inactiveText = Hex(SystemColors.InactiveSelectionHighlightTextColor);
		string active = Hex(SystemColors.HighlightColor);
		string activeText = Hex(SystemColors.HighlightTextColor);
		css.Append($".{CellClass}.{SelectedClass} {{ background-color: {inactive}; background-image: none; "
			+ $"color: {inactiveText}; }}\n");
		css.Append($".{CellClass}.{SelectedClass}.{SelectedActiveClass} {{ background-color: {active}; "
			+ $"color: {activeText}; }}\n");
		css.Append($".{RowHeaderClass}.{SelectedClass} {{ background-image: none; background-color: #DCEEF7; }}\n");
	}
}
