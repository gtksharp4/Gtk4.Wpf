using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace System.Windows.Controls;

/// <summary>
/// A tabular data control.
/// <para>
/// <strong>Phase-1 scope (functional minimal):</strong>
/// <list type="bullet">
///   <item>Supported: <see cref="ItemsSource"/>, explicit <see cref="Columns"/> (
///     <see cref="DataGridTextColumn"/>), <see cref="AutoGenerateColumns"/> (reflects
///     public readable properties), <see cref="SelectedItem"/>.</item>
///   <item>Not supported: cell editing, filtering, grouping, row details,
///     frozen columns, row/column headers resize, virtualization, copy/paste.</item>
/// </list>
/// </para>
/// GTK4 backing: a <see cref="Gtk.ScrolledWindow"/> wrapping a <see cref="Gtk.Grid"/>
/// of <see cref="Gtk.Label"/> cells. Each row is marked with a
/// <see cref="Gtk.GestureClick"/> for selection. Column generation split into
/// <c>DataGrid.Columns.cs</c>.
/// </summary>
public partial class DataGrid : Control
{
	// ── ItemsSource DP ────────────────────────────────────────────────────────

	/// <summary>The collection of rows to display.</summary>
	public static readonly DependencyProperty ItemsSourceProperty =
		DependencyProperty.Register(
			nameof(ItemsSource),
			typeof(IEnumerable),
			typeof(DataGrid),
			new PropertyMetadata(null, OnItemsSourceChanged));

	static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var dg = (DataGrid)d;
		dg.SubscribeCollectionChanged(e.NewValue as IEnumerable);
		dg.Rebuild(true);
	}

	static void OnAutoGenerateColumnsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((DataGrid)d).Rebuild(true);

	/// <summary>Gets or sets the items source.</summary>
	public IEnumerable? ItemsSource
	{
		get => (IEnumerable?)GetValue(ItemsSourceProperty);
		set => SetValue(ItemsSourceProperty, value);
	}

	// ── Columns ──────────────────────────────────────────────────────────────

	/// <summary>The explicit columns; generated columns (AutoGenerateColumns) are shown after them.</summary>
	public ObservableCollection<DataGridColumn> Columns { get; } =
		new ObservableCollection<DataGridColumn>();

	// ── AutoGenerateColumns DP ────────────────────────────────────────────────

	/// <summary>
	/// When <c>true</c>, after the explicit <see cref="Columns"/> one
	/// <see cref="DataGridTextColumn"/> is generated per public readable property
	/// of the items (a column per DataView column for a DataView).
	/// </summary>
	public static readonly DependencyProperty AutoGenerateColumnsProperty =
		DependencyProperty.Register(
			nameof(AutoGenerateColumns),
			typeof(bool),
			typeof(DataGrid),
			new PropertyMetadata(true, OnAutoGenerateColumnsChanged));

	/// <summary>Gets or sets automatic column generation.</summary>
	public bool AutoGenerateColumns
	{
		get => (bool?)GetValue(AutoGenerateColumnsProperty) ?? true;
		set => SetValue(AutoGenerateColumnsProperty, value);
	}

	// ── SelectedItem DP ───────────────────────────────────────────────────────

	/// <summary>The currently selected row item.</summary>
	public static readonly DependencyProperty SelectedItemProperty =
		DependencyProperty.Register(
			nameof(SelectedItem),
			typeof(object),
			typeof(DataGrid),
			new FrameworkPropertyMetadata(null,
				FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedItemChanged));

	static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
		=> ((DataGrid)d).ApplySelectedItem(e.NewValue);

	/// <summary>Gets or sets the selected row item.</summary>
	public object? SelectedItem
	{
		get => GetValue(SelectedItemProperty);
		set => SetValue(SelectedItemProperty, value);
	}

	/// <summary>Raised when <see cref="SelectedItem"/> changes.</summary>
	public event EventHandler? SelectionChanged;

	// ── GTK backing ──────────────────────────────────────────────────────────

	internal Gtk.ScrolledWindow? _scroll;
	internal Gtk.Grid? _grid;
	internal readonly List<object?> _rows = new List<object?>();
	bool _updating;

	// INPC subscription for the current ItemsSource (R8).
	System.Collections.Specialized.NotifyCollectionChangedEventHandler? _collectionChangedHandler;
	System.ComponentModel.ListChangedEventHandler? _listChangedHandler;
	IEnumerable? _prevItemsSource;

	/// <summary>Snapshot of items (populated when <see cref="ItemsSource"/> is set).</summary>
	public IReadOnlyList<object?> Items => _rows;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_scroll = new Gtk.ScrolledWindow();
		_grid = new Gtk.Grid();
		_grid.Mapped += (s, e) => RefitColumns();
		_grid.RowHomogeneous = false;
		_grid.ColumnHomogeneous = false;
		// The rows take their own height; the grid's background shows below them, as in WPF.
		_grid.Valign = Gtk.Align.Start;
		_scroll.Child = _grid;
		AttachChrome(_scroll, ChromeClass);
		AttachChrome(_grid, BodyClass);
		SyncScrollerSizing();
		Columns.CollectionChanged += (s, e) =>
		{
			// The grid moving its generated columns in or out of Columns is already part of a build.
			if (!_syncingGeneratedColumns) Rebuild();
		};
		Rebuild();
		return _scroll;
	}

	void SubscribeCollectionChanged(IEnumerable? source)
	{
		if (_collectionChangedHandler != null
		    && _prevItemsSource is System.Collections.Specialized.INotifyCollectionChanged old)
			old.CollectionChanged -= _collectionChangedHandler;
		if (_listChangedHandler != null && _prevItemsSource is System.ComponentModel.IBindingList oldList)
			oldList.ListChanged -= _listChangedHandler;
		_collectionChangedHandler = null;
		_listChangedHandler = null;
		_prevItemsSource = source;
		if (source is System.Collections.Specialized.INotifyCollectionChanged incc)
		{
			_collectionChangedHandler = (s, e) => Rebuild();
			incc.CollectionChanged += _collectionChangedHandler;
		}
		else if (source is System.ComponentModel.IBindingList list)
		{
			// A DataView reports its changes (rows, RowFilter, Sort) through ListChanged; a schema change also
			// changes the generated columns.
			_listChangedHandler = (s, e) => Rebuild(
				e.ListChangedType is System.ComponentModel.ListChangedType.PropertyDescriptorAdded
					or System.ComponentModel.ListChangedType.PropertyDescriptorDeleted
					or System.ComponentModel.ListChangedType.PropertyDescriptorChanged);
			list.ListChanged += _listChangedHandler;
		}
	}

	void SelectRow(object? item)
	{
		if (_updating) return;
		_updating = true;
		try { SetValue(SelectedItemProperty, item); }
		finally { _updating = false; }
		SelectionChanged?.Invoke(this, EventArgs.Empty);
	}

	void ApplySelectedItem(object? item) => SyncSelection();
}