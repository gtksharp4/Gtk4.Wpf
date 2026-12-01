using System.Collections.Generic;

namespace System.Windows.Controls;

public partial class DataGrid
{
	readonly List<(UIElement Element, object? Content)> _headerElements = new List<(UIElement, object?)>();

	// Releases the header elements of the previous grid build.
	void ReleaseHeaderElements()
	{
		foreach (var (element, content) in _headerElements)
			ContentResolution.Release(element, content);
		_headerElements.Clear();
	}

	// An element, template or inline header is hosted as is; any other header is a text label.
	Gtk.Widget CreateHeaderWidget(DataGridColumn column)
	{
		var header = column.Header;
		var element = ContentResolution.ResolveStructured(
			this, header, column.HeaderTemplate, column.HeaderTemplateSelector, out _);
		if (element != null)
		{
			_headerElements.Add((element, header));
			return element.Widget;
		}
		return new Gtk.Label(ContentResolution.ToText(header, column.HeaderStringFormat, this));
	}

	internal const string SortedHeaderClass = "wpf-datagrid-header-sorted";
	internal const string SortGlyphClass = "wpf-datagrid-sort-glyph";

	// The Aero sort glyph: a small gray-blue triangle centred at the top of the header, up for Ascending.
	Gtk.Widget AddSortGlyph(Gtk.Widget header, System.ComponentModel.ListSortDirection direction)
	{
		var glyph = new Gtk.Label(direction == System.ComponentModel.ListSortDirection.Ascending ? "▲" : "▼")
		{
			Halign = Gtk.Align.Center,
			Valign = Gtk.Align.Start,
			CanTarget = false,
			CanFocus = false,
		};
		AttachChrome(glyph, SortGlyphClass);
		var overlay = new Gtk.Overlay { Child = header };
		overlay.AddOverlay(glyph);
		return overlay;
	}
}
