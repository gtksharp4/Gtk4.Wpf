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
		return new RoundedWidthLabel(ContentResolution.ToText(header, column.HeaderStringFormat, this))
		{
			UseUnderline = true, // as the Gtk.Label(string) constructor: "contract_id" shows as "contractid"
		};
	}

	internal const string SortedHeaderClass = "wpf-datagrid-header-sorted";
	internal const string SortGlyphClass = "wpf-datagrid-sort-glyph";

	// The Aero2 sort arrow: an 8x4 triangle centred (to the half pixel, as WPF) under the header's top edge, apex up
	// for Ascending.
	Gtk.Widget AddSortGlyph(Gtk.Widget header, System.ComponentModel.ListSortDirection direction)
	{
		var glyph = new Gtk.DrawingArea
		{
			ContentHeight = DataGridSortArrow.Height,
			Halign = Gtk.Align.Fill,
			Valign = Gtk.Align.Start,
			MarginTop = 1,
			CanTarget = false,
			CanFocus = false,
		};
		glyph.DrawFunc = CairoDrawFunc.Wrap((cr, w, h) =>
		{
			cr.Translate((w - DataGridSortArrow.Width) / 2.0, 0);
			DataGridSortArrow.Paint(cr, direction);
		});
		glyph.AddCssClass(SortGlyphClass);
		var overlay = new Gtk.Overlay { Child = header };
		overlay.AddOverlay(glyph);
		return overlay;
	}
}
