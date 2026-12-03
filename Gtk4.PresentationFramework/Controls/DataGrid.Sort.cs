using System.Collections.Generic;
using System.ComponentModel;

namespace System.Windows.Controls;

public partial class DataGrid
{
	// ── CanUserSortColumns DP ─────────────────────────────────────────────────

	/// <summary>
	/// Whether the user can sort columns by clicking headers. Defaults to <c>true</c>.
	/// </summary>
	public static readonly DependencyProperty CanUserSortColumnsProperty =
		DependencyProperty.Register(
			nameof(CanUserSortColumns),
			typeof(bool),
			typeof(DataGrid),
			new PropertyMetadata(true));

	/// <summary>Gets or sets whether column-header clicks trigger sorting.</summary>
	public bool CanUserSortColumns
	{
		get => (bool?)GetValue(CanUserSortColumnsProperty) ?? true;
		set => SetValue(CanUserSortColumnsProperty, value);
	}

	// ── Sort seam ─────────────────────────────────────────────────────────────

	/// <summary>
	/// Toggles the sort on <paramref name="column"/>:
	/// null → Ascending → Descending (→ Ascending…). Clears all other columns'
	/// <see cref="DataGridColumn.SortDirection"/> and re-sorts the displayed rows.
	/// </summary>
	/// <remarks>
	/// Internal so unit tests can call it without GTK header click events.
	/// </remarks>
	internal void ToggleSort(DataGridColumn column)
	{
		if (!CanUserSortColumns) return;
		if (!column.CanUserSort) return;

		OnSorting(new DataGridSortingEventArgs(column));
	}

	/// <summary>Occurs before a column is sorted; a handler that sets Handled replaces the default sort.</summary>
	public event DataGridSortingEventHandler? Sorting;

	/// <summary>Raises <see cref="Sorting"/> and, unless it was handled, sorts by the column.</summary>
	protected virtual void OnSorting(DataGridSortingEventArgs eventArgs)
	{
		Sorting?.Invoke(this, eventArgs);
		if (!eventArgs.Handled)
			PerformSort(eventArgs.Column);
	}

	/// <summary>Sorts the rows by <paramref name="sortColumn"/>, cycling its direction and clearing the others'.</summary>
	public virtual void PerformSort(DataGridColumn sortColumn)
	{
		if (sortColumn == null) throw new ArgumentNullException(nameof(sortColumn));
		if (!CanUserSortColumns || !sortColumn.CanUserSort) return;

		// Cycle: null → Ascending → Descending → Ascending …
		var next = sortColumn.SortDirection == ListSortDirection.Ascending
			? ListSortDirection.Descending
			: ListSortDirection.Ascending;

		foreach (var col in Columns)
			if (!ReferenceEquals(col, sortColumn))
				col.SortDirection = null;
		if (_autoColumns != null)
			foreach (var col in _autoColumns)
				if (!ReferenceEquals(col, sortColumn))
					col.SortDirection = null;

		sortColumn.SortDirection = next;
		ApplySort(sortColumn, next);
	}

	void ApplySort(DataGridColumn column, ListSortDirection direction)
	{
		var path = ResolveSortPath(column);
		if (string.IsNullOrEmpty(path))
		{
			if (_grid != null) RebuildGrid();
			return;
		}

		_rows.Clear();
		if (ItemsSource == null) return;

		var first = System.Linq.Enumerable.FirstOrDefault(System.Linq.Enumerable.OfType<object>(ItemsSource));
		path = PropertyPath.ResolveOwner(first, path);
		var sorted = DataGridSort.SortItems(ItemsSource, path!, direction);
		_rows.AddRange(sorted);

		// Rebuild GTK grid if the widget has been realized.
		if (_grid != null)
			RebuildGrid();
		ExistingAutomationPeer?.NotifyChildrenChanged();
	}

	/// <summary>
	/// Returns the effective sort path for <paramref name="column"/>:
	/// uses <see cref="DataGridColumn.SortMemberPath"/> when set, otherwise falls
	/// back to the binding path of a <see cref="DataGridTextColumn"/>.
	/// </summary>
	static string? ResolveSortPath(DataGridColumn column)
	{
		if (!string.IsNullOrEmpty(column.SortMemberPath))
			return column.SortMemberPath;
		if (column is DataGridTextColumn tc)
			return tc.Binding?.PathString;
		return null;
	}

	/// <summary>Attaches a sort-click handler to a header label for a realized column.</summary>
	void AttachHeaderClick(Gtk.Widget header, DataGridColumn column)
	{
		var click = new Gtk.GestureClick();
		click.Pressed += (s, e) => ToggleSort(column);
		header.AddController(click);
	}

	// A right click on a drawn header is the DataGridColumnHeader's: its mouse events and ContextMenuOpening start
	// there and bubble to the grid, and its ContextMenu opens (the grid's own controller then skips the event).
	static void AttachHeaderSecondaryClick(Gtk.Widget widget, DataGridColumnHeader header)
	{
		var click = new Gtk.GestureClick { Button = 3 };
		click.Pressed += (s, e) =>
			header.DispatchGtkButton(GetEventKey(s), 3, new Point(e.X, e.Y), e.NPress, pressed: true);
		click.Released += (s, e) =>
			header.DispatchGtkButton(GetEventKey(s), 3, new Point(e.X, e.Y), e.NPress, pressed: false);
		widget.AddController(click);
	}
}
