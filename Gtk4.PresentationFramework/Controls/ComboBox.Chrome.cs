using System;

namespace System.Windows.Controls;

public partial class ComboBox
{
	const string ChromeClass = "wpf-combobox";

	// WPF's Aero2 ComboBox: a square 1 px #ACACAC border, a #F0F0F0 to #E5E5E5 vertical gradient, a small thin
	// chevron 8 px from the right border and text 6 px from the left, 22 px high for a 16 px text line. Adwaita's
	// rounded #CDC7C2 frame, 10 px chevron and 10 px inset are replaced. An app-set Background/BorderBrush comes
	// from the per-element provider, which has a higher priority. Gap: the hover/pressed fades are not reproduced.
	static readonly Lazy<Gtk.CssProvider> _chrome = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			"dropdown.wpf-combobox { min-height: 0; min-width: 0; padding: 0; margin: 0; } " +
			"button.wpf-combobox { border: 1px solid #ACACAC; border-radius: 0; background-color: #E5E5E5; " +
			"background-image: linear-gradient(to bottom, #F0F0F0, #E5E5E5); box-shadow: none; outline: none; " +
			"min-height: 0; min-width: 0; padding: 2px 0 2px 5px; margin: 0; } " +
			"button.wpf-combobox:hover { background-image: linear-gradient(to bottom, #ECF4FC, #DCECFC); " +
			"border-color: #7EB4EA; } " +
			"button.wpf-combobox:checked, button.wpf-combobox:active { " +
			"background-image: linear-gradient(to bottom, #DAECFC, #C4E0FC); border-color: #569DE5; } " +
			"button.wpf-combobox:disabled { background-image: none; background-color: #F0F0F0; " +
			"border-color: #ADB2B5; color: #838383; } " +
			"box.wpf-combobox { min-height: 0; margin: 0; padding: 0; } " +
			"label.wpf-combobox { min-height: 0; padding: 0; margin: 0; } " +
			"arrow.wpf-combobox { min-width: 0; min-height: 0; margin: 0; padding: 0; }");
		return provider;
	});

	// Below the per-element provider (600) so an explicit brush wins.
	const uint ChromePriority = 580;

	// A GTK 4 style provider reaches only the widget it is added to, so every part of the drop-down carries it.
	static void ApplyChrome(Gtk.Widget widget)
	{
		widget.StyleContext.AddProvider(_chrome.Value, ChromePriority);
		widget.AddCssClass(ChromeClass);
		for (var child = widget.FirstChild; child != null; child = child.NextSibling)
		{
			if (child is Gtk.Popover) continue;
			ApplyChrome(child);
		}
	}

	/// <summary>Width of the area that replaces GTK's arrow icon: WPF's 17 px arrow column less the 1 px border.</summary>
	internal const int ArrowAreaWidth = 16;

	// Aero2's arrow is the Path F1M0,0L2.667,2.667 5.333,0 5.333,-1.782 2.667,0.885 0,-1.782z (fill #606060). WPF
	// renders it pixel-snapped into a 5x4 box whose left edge is 12 px from the control's right edge and whose top is
	// the floor of the vertical centring of its 4.45 px bounds (measured from WPF).
	static void PaintArrow(Cairo.Context cr, int width, int height)
	{
		cr.Translate(width - 11, Math.Floor((height + 6 - 4.44833) / 2) - 3);
		cr.Scale(5 / 5.3334, 4 / 4.44833);
		cr.Translate(0, 1.78168);
		cr.SetSourceRGB(0x60 / 255.0, 0x60 / 255.0, 0x60 / 255.0);
		cr.MoveTo(0, 0);
		cr.LineTo(2.667, 2.667);
		cr.LineTo(5.3334, 0);
		cr.LineTo(5.3334, -1.78168);
		cr.LineTo(2.6667, 0.88501);
		cr.LineTo(0, -1.78168);
		cr.ClosePath();
		cr.Fill();
	}

	// GtkDropDown's arrow is a themed icon; the Aero2 chevron is drawn, so a drawing area takes its place.
	static void ReplaceArrow(Gtk.Widget dropDown)
	{
		if (FindDescendant(dropDown, "arrow") is not { Parent: Gtk.Box box } arrow) return;
		var art = new Gtk.DrawingArea { ContentWidth = ArrowAreaWidth, CanTarget = false, CanFocus = false };
		art.DrawFunc = CairoDrawFunc.Wrap(PaintArrow);
		art.AddCssClass("wpf-combobox-arrow");
		box.InsertChildAfter(art, arrow);
		box.Remove(arrow);
	}
}
