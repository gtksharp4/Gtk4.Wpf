namespace System.Windows.Controls;

public partial class MenuItem
{
	// An element header (WPF puts it in the item's ContentPresenter) is hosted as itself, so a TextBox or Button in a
	// menu works; a text header (string, TextBlock, AccessText) is the label of a button, which keeps access keys.
	Gtk.Box? _headerRow;
	UIElement? _hostedHeader;

	static bool IsElementHeader(object? header) => header is UIElement and not TextBlock and not AccessText;

	Gtk.Widget CreateHeaderRow(UIElement header)
	{
		_headerRow = new Gtk.Box(Gtk.Orientation.Horizontal, 0);
		HostHeader(header);
		// A click on the row outside the header's own controls clicks the item, as in WPF; a control in the header
		// claims its clicks.
		var click = new Gtk.GestureClick();
		click.Released += (s, e) => { if (IsEnabled) Activate(); };
		_headerRow.AddController(click);
		return _headerRow;
	}

	void HostHeader(UIElement header)
	{
		if (_hostedHeader != null)
		{
			_headerRow!.Remove(_hostedHeader.Widget);
			_hostedHeader.LogicalParent = null;
		}
		_hostedHeader = header;
		header.LogicalParent = this;
		header.Widget.Valign = Gtk.Align.Center;
		_headerRow!.Append(header.Widget);
	}

	/// <summary>Draws the item as a flat Aero2 menu row (in a <see cref="ContextMenu"/>): text left-aligned after the
	/// icon gutter, a highlight on hover instead of button chrome.</summary>
	internal void ApplyMenuRowChrome()
	{
		ContextMenu.EnsureChrome();
		Widget.AddCssClass(ContextMenu.ItemClass);
		if (_gtkButton?.Child is Gtk.Label label)
		{
			label.Xalign = 0f;
			label.Halign = Gtk.Align.Fill;
		}
	}
}
