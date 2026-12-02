using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>
/// The selection look of WPF's Aero2 TreeViewItem: the header of the selected item is the system highlight with
/// white text while the tree has keyboard focus within and the inactive highlight with dark text without it
/// (Selector.IsSelectionActive); the item has no hover fill. A click on the header selects the item and gives the tree
/// keyboard focus.
/// </summary>
/// <remarks>
/// The rules sit in a display provider below the element appearance CSS (priority 600), so an explicit item
/// Background or Foreground still wins, as in WPF. The header widget is the expander's label widget, so only the
/// header is filled, not the children below it.
/// </remarks>
public partial class TreeViewItem
{
	internal const string HeaderClass = "wpf-treeview-header";
	internal const string SelectedClass = "wpf-treeview-selected";

	static readonly Lazy<Gtk.CssProvider> _chrome = new Lazy<Gtk.CssProvider>(() =>
	{
		string inactive = Hex(SystemColors.InactiveSelectionHighlightBrush.Color);
		string inactiveText = Hex(SystemColors.InactiveSelectionHighlightTextBrush.Color);
		string active = Hex(SystemColors.HighlightBrush.Color);
		string activeText = Hex(SystemColors.HighlightTextBrush.Color);
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			$".{HeaderClass} {{ padding: 0 0 0 1px; }}\n"
			+ $".{HeaderClass}.{SelectedClass} {{ background-color: {inactive}; background-image: none; "
			+ $"color: {inactiveText}; }}\n"
			+ $".{HeaderClass}.{SelectedClass} * {{ color: {inactiveText}; }}\n"
			+ $".{TreeView.ActiveClass} .{HeaderClass}.{SelectedClass} {{ background-color: {active}; "
			+ $"color: {activeText}; }}\n"
			+ $".{TreeView.ActiveClass} .{HeaderClass}.{SelectedClass} * {{ color: {activeText}; }}\n");
		Gtk.StyleContext.AddProviderForDisplay(Gdk.Display.Default!, provider, 590);
		return provider;
	});

	static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

	// The widget carrying the header classes and the click controller; replaced when the header changes.
	Gtk.Widget? _chromeWidget;

	// Marks the header widget (class, click) and its selected state. Called whenever the widget, header or
	// selection changes.
	void SyncChrome()
	{
		var header = _headerHost;
		if (header == null) return;
		if (!ReferenceEquals(header, _chromeWidget))
		{
			_ = _chrome.Value;
			header.AddCssClass(HeaderClass);
			var click = new Gtk.GestureClick();
			click.Pressed += (s, e) => SelectFromClick();
			header.AddController(click);
			_chromeWidget = header;
		}
		bool on = IsSelected;
		if (header.HasCssClass(SelectedClass) == on) return;
		if (on) header.AddCssClass(SelectedClass);
		else header.RemoveCssClass(SelectedClass);
	}

	void SelectFromClick()
	{
		_row?.GrabFocus(); // focus within the tree, so the active look shows
		IsSelected = true;
	}

	/// <summary>The tree this item belongs to, through the logical parents.</summary>
	internal TreeView? OwnerTree
	{
		get
		{
			for (UIElement? p = LogicalParent; p != null; p = p.LogicalParent)
				if (p is TreeView tree) return tree;
			return null;
		}
	}
}
