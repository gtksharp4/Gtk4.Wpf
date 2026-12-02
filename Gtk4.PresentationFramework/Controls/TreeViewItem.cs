using System.Collections.Generic;

namespace System.Windows.Controls;

/// <summary>
/// A node in a <see cref="TreeView"/>: a header row (the expander toggle column, then the header) above a vertical
/// <see cref="Gtk.Box"/> of child item widgets that is indented by the toggle column, as in WPF's Aero2 template.
/// <para>
/// GTK-widget choice: <c>Gtk.TreeExpander</c>+<c>Gtk.ListView</c> requires a full
/// <c>Gio.ListModel</c> tree model, and <c>Gtk.Expander</c> cannot draw Aero2's triangle, indent its children or
/// keep the toggle column of a leaf. A recursive <c>Gtk.Box</c> tree directly hosts UIElement children.
/// </para>
/// </summary>
public partial class TreeViewItem : HeaderedItemsControl
{
	/// <summary>Raised when <see cref="IsSelected"/> changes.</summary>
	public event EventHandler? Selected;

	/// <summary>Raised when <see cref="IsSelected"/> becomes <c>false</c>.</summary>
	public event EventHandler? Unselected;

	// ── IsExpanded DP ─────────────────────────────────────────────────────────

	/// <summary><c>true</c> when child items are visible.</summary>
	public static readonly DependencyProperty IsExpandedProperty =
		DependencyProperty.Register(nameof(IsExpanded), typeof(bool), typeof(TreeViewItem),
			new PropertyMetadata(false, OnIsExpandedChanged));

	static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var tvi = (TreeViewItem)d;
		if (tvi._root == null) return; // widget not yet created — applied in CreateItemsWidget
		tvi.SyncExpanded();
	}

	/// <summary>Gets or sets whether child items are expanded.</summary>
	public bool IsExpanded
	{
		get => (bool?)GetValue(IsExpandedProperty) == true;
		set => SetValue(IsExpandedProperty, value);
	}

	// ── IsSelected DP ─────────────────────────────────────────────────────────

	/// <summary><c>true</c> when this item is the selected item in its <see cref="TreeView"/>.</summary>
	public static readonly DependencyProperty IsSelectedProperty =
		DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(TreeViewItem),
			new FrameworkPropertyMetadata(false,
				FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsSelectedChanged));

	static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var tvi = (TreeViewItem)d;
		tvi.SyncChrome();
		if ((bool?)e.NewValue == true)
		{
			// A nested item has no handler of the tree, so the tree learns of it here.
			tvi.OwnerTree?.ItemSelected(tvi);
			tvi.Selected?.Invoke(tvi, EventArgs.Empty);
		}
		else
			tvi.Unselected?.Invoke(tvi, EventArgs.Empty);
	}

	/// <summary>Gets or sets whether this item is selected.</summary>
	public bool IsSelected
	{
		get => (bool?)GetValue(IsSelectedProperty) == true;
		set => SetValue(IsSelectedProperty, value);
	}

	// ── GTK backing ───────────────────────────────────────────────────────────

	Gtk.Box? _root;
	Gtk.Box? _row;
	Gtk.Box? _headerHost;
	Gtk.Label? _headerLabel;
	Gtk.Box? _childBox;

	bool Built => Widget != null; // creates the widget on first use

	/// <summary>The header cell (the selection fill).</summary>
	internal Gtk.Widget? HeaderWidget => Built ? _headerHost : null;

	/// <summary>The expander toggle, once the widget exists.</summary>
	internal Gtk.Widget? ToggleWidget => Built ? _toggle : null;

	/// <summary>The box holding the child items, once the widget exists.</summary>
	internal Gtk.Widget? ChildrenWidget => Built ? _childBox : null;

	/// <summary>The focusable header row, once the widget exists.</summary>
	internal Gtk.Widget? RowWidget => Built ? _row : null;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateItemsWidget()
	{
		_root = new Gtk.Box(Gtk.Orientation.Vertical, 0);
		_row = new Gtk.Box(Gtk.Orientation.Horizontal, 0) { Focusable = true };
		_row.Append(CreateToggle());
		_headerHost = new Gtk.Box(Gtk.Orientation.Horizontal, 0);
		_headerHost.AddCssClass(HeaderClass);
		_row.Append(_headerHost);
		_root.Append(_row);
		_childBox = new Gtk.Box(Gtk.Orientation.Vertical, 0) { MarginStart = ToggleColumnWidth };
		_root.Append(_childBox);
		ApplyHeader();
		InstallRowInput();
		SyncExpanded();
		SyncChrome();
		return _root;
	}

	/// <inheritdoc/>
	protected override void OnHeaderChanged(object? oldHeader, object? newHeader)
	{
		if (_root == null) return;
		ApplyHeader();
		SyncChrome();
	}

	void ApplyHeader()
	{
		var widget = ResolveHeaderWidget();
		if (widget == null)
		{
			_headerLabel ??= new Gtk.Label(string.Empty) { Xalign = 0f };
			_headerLabel.Text = HeaderText;
			widget = _headerLabel;
		}
		var current = _headerHost!.FirstChild;
		if (ReferenceEquals(current, widget)) return;
		if (current != null) _headerHost.Remove(current);
		if (widget.Parent is Gtk.Box other && !ReferenceEquals(other, _headerHost)) other.Remove(widget);
		_headerHost.Append(widget);
	}

	// Shows the children and the toggle state of IsExpanded.
	void SyncExpanded()
	{
		_childBox!.Visible = IsExpanded;
		_toggle?.QueueDraw();
	}

	/// <inheritdoc/>
	protected override void AddItemWidget(Gtk.Widget w)
	{
		_childBox!.Append(w);
		_toggle?.QueueDraw();
	}

	/// <inheritdoc/>
	protected override void RemoveItemWidget(Gtk.Widget w)
	{
		_childBox!.Remove(w);
		_toggle?.QueueDraw();
	}
}
