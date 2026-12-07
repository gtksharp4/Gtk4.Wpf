namespace System.Windows.Controls;

public partial class TextBox
{
	readonly SelectionCss _selectionCss = new SelectionCss();
	Gdk.RGBA? _selectionFocused;
	Gdk.RGBA? _selectionInactive;

	/// <summary>The CSS of the selection colours (consumed by the WinUI layer and its tests).</summary>
	internal SelectionCss SelectionColorsCss => _selectionCss;

	/// <summary>Sets the selection colours of the focused and the unfocused box; null leaves a state to the theme.</summary>
	internal void SetSelectionColors(Gdk.RGBA? focused, Gdk.RGBA? inactive)
	{
		_selectionFocused = focused;
		_selectionInactive = inactive;
		ApplySelectionColors();
	}

	// A style provider reaches the widget it is added to and not its children: the entry paints its selection in its
	// GtkText child, the text view in its own nodes.
	void ApplySelectionColors()
	{
		Gtk.Widget? target = _textView;
		if (_entry != null)
			for (var child = _entry.FirstChild; child != null && target == null; child = child.NextSibling)
				if (child.CssName == "text")
					target = child;
		_selectionCss.Apply(target, _selectionFocused, _selectionInactive);
	}
}
