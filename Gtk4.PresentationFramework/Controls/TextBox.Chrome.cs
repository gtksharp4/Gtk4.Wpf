using System;

namespace System.Windows.Controls;

public partial class TextBox
{
	const string ChromeClass = "wpf-textbox";

	// WPF's Aero2 TextBox template: a square 1 px #ABADB3 border, a white background and a 2 px text margin
	// (WPF text starts about 3 px from the outer edge), and an IsEnabled=false trigger of Opacity 0.56 on the whole
	// border, which is also what fades the text. The multiline textview and its text node are transparent in every
	// state (the theme fills them, grey when disabled): the scrolled window is the box and paints the Background, as
	// WPF's Border does, so a translucent Background shows what is behind the box. Adwaita's rounded #CDC7C2 frame,
	// 10 px inset and opaque grey disabled fill are replaced; an app-set Background/BorderBrush/BorderThickness
	// comes from the per-element provider, which has a higher priority. Gap: the Aero2 hover/focus border colours
	// are not reproduced.
	static readonly Lazy<Gtk.CssProvider> _chrome = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			"entry.wpf-textbox { border: 1px solid #ABADB3; border-radius: 0; background-color: #fff; " +
			"background-image: none; box-shadow: none; padding: 1px 2px; min-height: 0; } " +
			"entry.wpf-textbox:disabled { opacity: 0.56; background-color: #fff; color: #000; } " +
			"scrolledwindow.wpf-textbox { border: 1px solid #ABADB3; border-radius: 0; background-color: #fff; " +
			"box-shadow: none; } " +
			"scrolledwindow.wpf-textbox:disabled { opacity: 0.56; } " +
			"textview.wpf-textbox, textview.wpf-textbox > text { background-color: transparent; color: #000; } " +
			"textview.wpf-textbox:disabled, textview.wpf-textbox:disabled > text { background-color: transparent; color: #000; }");
		return provider;
	});

	// Below the per-element provider (600) so an explicit brush wins.
	const uint ChromePriority = 580;

	static void ApplyChrome(Gtk.Widget widget)
	{
		widget.StyleContext.AddProvider(_chrome.Value, ChromePriority);
		widget.AddCssClass(ChromeClass);
	}
}
