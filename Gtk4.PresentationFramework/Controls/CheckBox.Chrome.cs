using System;

namespace System.Windows.Controls;

public partial class CheckBox
{
	const string ChromeClass = "wpf-checkbox";

	// WPF's Aero2 CheckBox glyph: a square 13x13 box with a 1 px #707070 border and a white fill, the content 4 px
	// to its right. Adwaita's 16 px rounded #BFB8B1 box and wider content gap are replaced. An app-set
	// Background/BorderBrush comes from the per-element provider, which has a higher priority.
	// Gap: the hover/pressed fades and the indeterminate glyph are not reproduced.
	static readonly Lazy<Gtk.CssProvider> _chrome = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			"checkbutton.wpf-checkbox { padding: 0; margin: 0; border-spacing: 4px; min-height: 0; } " +
			"check.wpf-checkbox { min-width: 12px; min-height: 11px; -gtk-icon-size: 11px; margin: 0; padding: 0; " +
			"border: 1px solid #707070; border-radius: 0; background-color: #fff; background-image: none; " +
			"box-shadow: none; outline: none; color: #212121; } " +
			"check.wpf-checkbox:hover { background-color: #F3F9FF; border-color: #5593FF; } " +
			"check.wpf-checkbox:active { background-color: #D9ECFF; border-color: #3C77DD; } " +
			"check.wpf-checkbox:disabled { background-color: #F4F4F4; border-color: #ADB2B5; } " +
			"check.wpf-checkbox:checked, check.wpf-checkbox:indeterminate { background-color: #fff; " +
			"background-image: none; border-color: #707070; color: #212121; } " +
			"label.wpf-checkbox { margin: 0; transform: translateY(-1px); padding: 0; min-height: 0; }");
		return provider;
	});

	// Below the per-element provider (600) so an explicit brush wins.
	const uint ChromePriority = 580;

	static void ApplyChrome(Gtk.Widget widget)
	{
		widget.StyleContext.AddProvider(_chrome.Value, ChromePriority);
		widget.AddCssClass(ChromeClass);
		for (var child = widget.FirstChild; child != null; child = child.NextSibling) ApplyChrome(child);
	}

	// WPF places the glyph by VerticalContentAlignment (Top by default) instead of centring it on a tall line.
	static void AlignGlyph(Gtk.CheckButton check, VerticalAlignment alignment)
	{
		if (check.FirstChild is not { CssName: "check" } glyph) return;
		glyph.MarginStart = glyph.MarginEnd = glyph.MarginTop = glyph.MarginBottom = 1;
		glyph.Valign = alignment switch
		{
			VerticalAlignment.Center => Gtk.Align.Center,
			VerticalAlignment.Bottom => Gtk.Align.End,
			VerticalAlignment.Stretch => Gtk.Align.Fill,
			_ => Gtk.Align.Start,
		};
	}
}
