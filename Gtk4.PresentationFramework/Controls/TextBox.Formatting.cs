using System;

namespace System.Windows.Controls;

/// <summary>
/// The hook that lets a host (the WinUI RichEditBox) put <see cref="Gtk.TextTag"/>s on the text of a multiline box:
/// the view, and a notice whenever the buffer was refilled (which drops tags) or the widget was created.
/// </summary>
public partial class TextBox
{
	/// <summary>The text view of a multiline box once its widget exists; null for a single-line box.</summary>
	internal Gtk.TextView? FormatView => _textView;

	/// <summary>Raised when the multiline widget was created or its buffer text replaced, so tags must be applied again.</summary>
	internal event Action? FormatViewSynced;

	void RaiseFormatViewSynced() => FormatViewSynced?.Invoke();

	/// <summary>Redraws after tags changed (the raster paint of the text is off while tags exist).</summary>
	internal void RefreshFormatView()
	{
		(_textView as RasterTextView)?.RefreshRaster();
		_textView?.QueueDraw();
	}
}
