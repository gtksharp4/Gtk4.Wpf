namespace System.Windows.Controls;

public partial class ContextMenu
{
	internal const string ChromeClass = "wpf-contextmenu";
	internal const string ItemClass = "wpf-menuitem";

	// WPF's Aero2 context menu, as measured from WPF: a square 1 px #959595 frame on #F5F5F5 with 2 px padding, the
	// icon gutter (#F1F1F1, 28 px from the padding) closed by a #E2E3E3 line and a white one, and a drop shadow.
	// Items are 22 px flat rows whose content starts 36 px into the row and ends 50 px before its right edge; the
	// hovered row is #3D26A0DA framed by #26A0DA. GTK's popover arrow, rounded frame and button chrome are replaced.
	// Display-wide: a widget's provider reaches only its own CSS node, not the popover contents or the rows.
	static readonly Lazy<Gtk.CssProvider> _chrome = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			$"popover.{ChromeClass} {{ padding: 0; margin: 0; background: none; box-shadow: none; }}\n"
			+ $"popover.{ChromeClass} > contents {{ border: 1px solid #959595; border-radius: 0; padding: 2px; "
			+ "margin: 0 5px 5px 0; min-width: 0; min-height: 0; color: #000000; background-color: #F5F5F5; "
			+ "background-image: linear-gradient(to right, transparent 2px, #F1F1F1 2px, #F1F1F1 30px, "
			+ "#E2E3E3 30px, #E2E3E3 31px, #FFFFFF 31px, #FFFFFF 32px, transparent 32px); "
			+ "box-shadow: 3px 3px 4px rgba(0, 0, 0, 0.35); }\n"
			+ $"box.{ChromeClass} {{ margin: 0; padding: 0; }}\n"
			+ $".{ItemClass} {{ min-height: 20px; min-width: 0; margin: 0; padding: 0 50px 0 35px; "
			+ "border: 1px solid transparent; border-radius: 0; background: none; box-shadow: none; outline: none; "
			+ "color: #000000; font-weight: normal; }\n"
			+ $".{ItemClass} > label {{ margin: 0; padding: 0; }}\n"
			+ $".{ItemClass}:hover {{ background-color: rgba(38, 160, 218, 0.239); background-image: none; "
			+ "border-color: #26A0DA; }\n"
			+ $".{ItemClass}:disabled, .{ItemClass}:disabled > label {{ color: #707070; background: none; "
			+ "border-color: transparent; }\n");
		Gtk.StyleContext.AddProviderForDisplay(Gdk.Display.Default!, provider, 590);
		return provider;
	});

	internal static void EnsureChrome() => _ = _chrome.Value;

	// WPF's default placement (MousePoint) puts the menu's top-left corner at the mouse; without a point the menu
	// opens below the placement widget's left edge. GTK flips the menu when it would leave the screen, as WPF does.
	void ApplyPlacement(Gtk.Popover popover, Gtk.Widget anchor, Point? point)
	{
		popover.Position = Gtk.PositionType.Bottom;
		popover.Halign = Gtk.Align.Start;
		if (point is { } p && Placement is PlacementMode.MousePoint or PlacementMode.Mouse)
			popover.PointingTo = new Gdk.Rectangle((int)Math.Round(p.X), (int)Math.Round(p.Y), 1, 1);
		else
			popover.PointingTo = new Gdk.Rectangle(0, 0, Math.Max(1, anchor.Width), Math.Max(1, anchor.Height));
		popover.SetOffset(0, point.HasValue ? -1 : 0);
	}
}
