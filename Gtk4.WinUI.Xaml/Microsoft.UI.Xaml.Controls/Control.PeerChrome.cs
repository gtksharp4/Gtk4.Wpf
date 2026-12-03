namespace Microsoft.UI.Xaml.Controls;

public partial class Control
{
	/// <summary>
	/// A GTK check button hosting a template keeps a 1 px margin around its (empty) indicator node, which moves the
	/// template 2 px off the control's edge; the template draws everything, so the host adds nothing.
	/// </summary>
	void ClearTemplatedHostChrome()
	{
		if (this is Primitives.ToggleButton && Peer.Widget is Gtk.CheckButton { FirstChild: { } indicator })
			indicator.MarginStart = indicator.MarginEnd = indicator.MarginTop = indicator.MarginBottom = 0;
	}
}
