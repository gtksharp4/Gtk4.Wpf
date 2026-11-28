namespace System.Windows.Controls;

/// <summary>
/// A Grid of rows and columns (<see cref="ColumnDefinitions"/>/<see cref="RowDefinitions"/>, the attached
/// Row/Column/RowSpan/ColumnSpan properties). Its GTK container measures and allocates through the WPF track
/// algorithm (Grid.Layout.cs): pixel tracks keep their length, Auto tracks fit their children, star tracks share the
/// rest by weight within Min/Max, and a child that overflows its cell is clipped to it.
/// </summary>
public partial class Grid : Panel
{
	// ── Attached properties ──────────────────────────────────────────────────────

	/// <summary>Attached: zero-based row index.</summary>
	public static readonly DependencyProperty RowProperty =
		DependencyProperty.RegisterAttached("Row", typeof(int), typeof(Grid),
			new PropertyMetadata(0, OnCellPropertyChanged));

	/// <summary>Attached: zero-based column index.</summary>
	public static readonly DependencyProperty ColumnProperty =
		DependencyProperty.RegisterAttached("Column", typeof(int), typeof(Grid),
			new PropertyMetadata(0, OnCellPropertyChanged));

	/// <summary>Attached: number of rows the child spans (≥1).</summary>
	public static readonly DependencyProperty RowSpanProperty =
		DependencyProperty.RegisterAttached("RowSpan", typeof(int), typeof(Grid),
			new PropertyMetadata(1, OnCellPropertyChanged));

	/// <summary>Attached: number of columns the child spans (≥1).</summary>
	public static readonly DependencyProperty ColumnSpanProperty =
		DependencyProperty.RegisterAttached("ColumnSpan", typeof(int), typeof(Grid),
			new PropertyMetadata(1, OnCellPropertyChanged));

	/// <summary>Gets the row index of <paramref name="element"/>.</summary>
	public static int GetRow(UIElement element) => (int)element.GetValue(RowProperty)!;
	/// <summary>Sets the row index of <paramref name="element"/>.</summary>
	public static void SetRow(UIElement element, int value) => element.SetValue(RowProperty, value);

	/// <summary>Gets the column index of <paramref name="element"/>.</summary>
	public static int GetColumn(UIElement element) => (int)element.GetValue(ColumnProperty)!;
	/// <summary>Sets the column index of <paramref name="element"/>.</summary>
	public static void SetColumn(UIElement element, int value) => element.SetValue(ColumnProperty, value);

	/// <summary>Gets the row span of <paramref name="element"/>.</summary>
	public static int GetRowSpan(UIElement element) => (int)element.GetValue(RowSpanProperty)!;
	/// <summary>Sets the row span of <paramref name="element"/>.</summary>
	public static void SetRowSpan(UIElement element, int value) => element.SetValue(RowSpanProperty, value);

	/// <summary>Gets the column span of <paramref name="element"/>.</summary>
	public static int GetColumnSpan(UIElement element) => (int)element.GetValue(ColumnSpanProperty)!;
	/// <summary>Sets the column span of <paramref name="element"/>.</summary>
	public static void SetColumnSpan(UIElement element, int value) => element.SetValue(ColumnSpanProperty, value);

	// ── Row / Column definitions ─────────────────────────────────────────────────

	/// <summary>Column width definitions. An empty collection means one auto column.</summary>
	public ColumnDefinitionCollection ColumnDefinitions { get; }

	/// <summary>Row height definitions. An empty collection means one auto row.</summary>
	public RowDefinitionCollection RowDefinitions { get; }

	/// <summary>Initializes a new instance of the <see cref="Grid"/> class.</summary>
	public Grid()
	{
		ColumnDefinitions = new ColumnDefinitionCollection(this);
		RowDefinitions = new RowDefinitionCollection(this);
		Loaded += OnSharedSizeLoaded;
		Unloaded += OnSharedSizeUnloaded;
	}

	/// <summary>
	/// The logical children are the column and row definitions, then the <see cref="Panel.Children"/>.
	/// </summary>
	protected internal override System.Collections.IEnumerator LogicalChildren
	{
		get
		{
			var all = new System.Collections.Generic.List<object>();
			all.AddRange(ColumnDefinitions);
			all.AddRange(RowDefinitions);
			foreach (var child in Children) all.Add(child);
			return all.GetEnumerator();
		}
	}

	// ── GTK backing ──────────────────────────────────────────────────────────────

	GridWidget? _grid;

	/// <inheritdoc/>
	internal override bool IsWidgetCreated => _grid != null;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_grid = new GridWidget(this);
		foreach (var child in Children)
			AttachChild(child);
		return _grid;
	}

	/// <inheritdoc/>
	protected override void AddChildWidget(UIElement child)
	{
		AttachChild(child);
		if (_scopeElement != null) RefreshSharedSize();
	}

	/// <inheritdoc/>
	protected override void RemoveChildWidget(UIElement child)
	{
		_grid!.Remove(child.Widget);
		_grid.QueueResize();
		if (_scopeElement != null) RefreshSharedSize();
	}

	void AttachChild(UIElement child)
	{
		foreach (var c in ColumnDefinitions) c.Owner = this;
		foreach (var r in RowDefinitions) r.Owner = this;
		_grid!.Append(child.Widget);
	}

	// A track length changed after its children were measured: their slot caps read it, so re-measure them.
	internal void OnTrackLengthChanged()
	{
		if (!RefreshSharedSize()) ReapplyTracks();
	}

	internal void ReapplyTracks()
	{
		RefreshSlotCaps(this);
		_gtkColumns = _gtkRows = null;
		_grid?.QueueResize();
	}

	// When an attached cell property changes, re-attach the child.
	static void OnCellPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is UIElement child && child.LogicalParent is Grid grid && grid._grid != null)
		{
			grid._grid.QueueResize();
			if (grid._scopeElement != null) grid.RefreshSharedSize();
		}
	}
}