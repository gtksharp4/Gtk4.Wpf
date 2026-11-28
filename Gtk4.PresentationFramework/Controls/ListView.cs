namespace System.Windows.Controls;

/// <summary>
/// A <see cref="ListBox"/> whose rows can be shaped by a <see cref="View"/>. With a <see cref="GridView"/> the
/// list shows a header row of column headers above the rows, one cell per column.
/// <para>
/// Mapping: the rows stay the <see cref="Gtk.ListBox"/> of <see cref="ListBox"/>, with one row per item, so
/// selection, keyboard and automation are unchanged. Without a view the widget is that list. When a view is set
/// before the widget exists the widget is a vertical <see cref="Gtk.Box"/>; with a <see cref="GridView"/> it holds the
/// header (a one-row list, so it gets the padding of the rows)
/// above a <see cref="Gtk.ScrolledWindow"/> around the rows: the header stays put while
/// the rows scroll (a view set later is a first, non-selectable row of the list instead, which scrolls with them),
/// and the header and rows follow the same horizontal adjustment. Each <see cref="ListViewItem"/> hosts the
/// view's row presenter instead of a content presenter.
/// </para>
/// </summary>
public partial class ListView : ListBox
{
	/// <summary>Identifies the <see cref="View"/> property.</summary>
	public static readonly DependencyProperty ViewProperty =
		DependencyProperty.Register(nameof(View), typeof(ViewBase), typeof(ListView),
			new PropertyMetadata(null, OnViewChanged));

	Gtk.Box? _root;
	Gtk.ScrolledWindow? _bodyScroller;
	Gtk.ScrolledWindow? _headerScroller;
	Gtk.ListBox? _headerList;
	Gtk.ListBoxRow? _headerRow;
	UIElement? _header;

	/// <summary>The header element of the current view, or null.</summary>
	internal UIElement? HeaderElement => _header;

	/// <summary>The scroller around the rows while a header is shown, or null.</summary>
	internal Gtk.ScrolledWindow? BodyScroller => _bodyScroller;

	/// <summary>Gets or sets the view that shapes the header and the rows; null shows the plain list.</summary>
	public ViewBase? View
	{
		get => (ViewBase?)GetValue(ViewProperty);
		set => SetValue(ViewProperty, value);
	}

	static void OnViewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
		=> ((ListView)d).ApplyView();

	/// <inheritdoc/>
	protected override Gtk.Widget CreateItemsWidget()
	{
		var list = base.CreateItemsWidget();
		// The widget is fixed once made: a list that starts without a view stays the bare list, and a view set
		// later falls back to a first, non-selectable row of the list (which scrolls with the rows).
		if (View == null) return list;
		// Explicit, so the body scroller Vexpand does not propagate to a Box-backed parent (a StackPanel).
		_root = new Gtk.Box(Gtk.Orientation.Vertical, 0) { Vexpand = false };
		_root.Append(list);
		ApplyHeader();
		return _root;
	}

	/// <inheritdoc/>
	protected override bool IsItemItsOwnContainerOverride(object? item) => item is ListViewItem;

	internal override ListBoxItem CreateItemContainer() => new ListViewItem();

	internal override void OnContainerCreated(ListBoxItem container)
	{
		if (container is ListViewItem item) item.OwnerListView = this;
	}

	/// <inheritdoc/>
	protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (_bodyScroller != null && (e.Property == HeightProperty || e.Property == WidthProperty))
			SyncScrollerSizing();
	}

	void ApplyView()
	{
		ApplyHeader();
		foreach (var container in _containers)
			if (container is ListViewItem) container.RebuildRowContent();
	}

	void ApplyHeader()
	{
		if (_gtkListBox == null) return;
		DetachHeader();
		_header = View?.CreateHeader();
		if (_header == null) return;
		_header.LogicalParent = this;

		_headerRow = new Gtk.ListBoxRow { Selectable = false, Activatable = false, Child = _header.Widget };
		if (_root == null)
		{
			_gtkListBox.Insert(_headerRow, 0);
			return;
		}
		_headerList = new Gtk.ListBox { SelectionMode = Gtk.SelectionMode.None };
		_headerList.Append(_headerRow);
		_bodyScroller = new Gtk.ScrolledWindow { Vexpand = false };
		_headerScroller = new Gtk.ScrolledWindow
		{
			HscrollbarPolicy = Gtk.PolicyType.External,
			VscrollbarPolicy = Gtk.PolicyType.Never,
			Child = _headerList,
		};
		_headerScroller.Hadjustment = _bodyScroller.Hadjustment;
		SyncScrollerSizing();

		_root.Remove(_gtkListBox);
		_bodyScroller.Child = _gtkListBox;
		_root.Append(_headerScroller);
		_root.Append(_bodyScroller);
	}

	void DetachHeader()
	{
		if (_header != null)
		{
			_header.LogicalParent = null;
			_header = null;
		}
		if (_root == null)
		{
			if (_headerRow != null) _gtkListBox!.Remove(_headerRow);
			_headerRow = null;
			return;
		}
		if (_bodyScroller == null) return;
		_headerRow!.Child = null!;
		_bodyScroller.Child = null!;
		_root.Remove(_headerScroller!);
		_root.Remove(_bodyScroller);
		_root.Append(_gtkListBox!);
		_bodyScroller = null;
		_headerScroller = null;
		_headerList = null;
		_headerRow = null;
	}

	// An explicit size is the size of the list (the rows scroll inside it); otherwise the list asks for the room
	// of all its rows and shrinks when its parent gives it less.
	void SyncScrollerSizing()
	{
		if (_bodyScroller == null) return;
		_bodyScroller.PropagateNaturalHeight = double.IsNaN(Height);
		_bodyScroller.PropagateNaturalWidth = double.IsNaN(Width);
	}
}
