using System.Collections.Generic;
using System.Linq;
using System.Windows.Documents;

namespace System.Windows.Controls;

public partial class TextBlock
{
	/// <summary>Routes a click on a hyperlink shown by this block's label to the Hyperlink element.</summary>
	/// <remarks>
	/// A GtkListBox claims the click sequence for row selection, which denies the label's own link gesture, so
	/// a capture-phase click on the label activates the link under the pointer first. Every href that belongs to
	/// one of the block's own links is claimed, so GTK never tries to show it: an unhandled RequestNavigate in
	/// WPF does not open a browser either.
	/// </remarks>
	void AttachHyperlinks()
	{
		var label = _label;
		label.ActivateLink += (s, e) =>
		{
			var href = e.Args.Length > 0 ? e.Args[0] as string : null;
			var link = FindHyperlink(href);
			if (link == null)
			{
				if (Hyperlink.IsSyntheticHref(href)) e.RetVal = true;
				return;
			}
			link.OnClick();
			e.RetVal = true;
		};

		string? pressed = null;
		var click = new Gtk.GestureClick { Button = 1, PropagationPhase = Gtk.PropagationPhase.Capture };
		click.Pressed += (o, e) =>
		{
			pressed = label.CurrentUri;
			if (pressed != null && FindHyperlink(pressed) != null)
				click.SetState(Gtk.EventSequenceState.Claimed);
			else
				pressed = null;
		};
		click.Released += (o, e) =>
		{
			var href = pressed;
			pressed = null;
			if (href != null && label.CurrentUri == href) FindHyperlink(href)?.OnClick();
		};
		label.AddController(click);
	}

	internal Hyperlink? FindHyperlink(string? href)
	{
		if (href == null) return null;
		List<Hyperlink> links = AutomationHyperlinks().ToList();
		return links.FirstOrDefault(l => l.Href == href)
			?? links.FirstOrDefault(l => l.SyntheticHref == href)
			?? links.FirstOrDefault(l => l.NavigateUri?.OriginalString == href);
	}
}
