using System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Where an input method places its candidate window relative to a text control.</summary>
public enum CandidateWindowAlignment
{
	Default = 0,
	BottomEdge = 1,
}

/// <summary>The formatting shortcuts a <see cref="RichEditBox"/> does not act on.</summary>
[Flags]
public enum DisabledFormattingAccelerators : uint
{
	None = 0,
	Bold = 1,
	Italic = 2,
	Underline = 4,
	All = 4294967295,
}

/// <summary>The formats a <see cref="RichEditBox"/> puts on the clipboard when text is copied or cut.</summary>
public enum RichEditClipboardFormat
{
	AllFormats = 0,
	PlainText = 1,
}

/// <summary>Arguments of the Paste event of a text control; setting Handled stops the paste.</summary>
public sealed class TextControlPasteEventArgs
{
	internal TextControlPasteEventArgs()
	{
	}

	public bool Handled { get; set; }
}

/// <summary>Arguments of CopyingToClipboard; setting Handled stops the copy.</summary>
public sealed class TextControlCopyingToClipboardEventArgs
{
	internal TextControlCopyingToClipboardEventArgs()
	{
	}

	public bool Handled { get; set; }
}

/// <summary>Arguments of CuttingToClipboard; setting Handled stops the cut.</summary>
public sealed class TextControlCuttingToClipboardEventArgs
{
	internal TextControlCuttingToClipboardEventArgs()
	{
	}

	public bool Handled { get; set; }
}

public delegate void TextControlPasteEventHandler(object sender, TextControlPasteEventArgs e);

/// <summary>Arguments of ContextMenuOpening: the cursor position; setting Handled keeps the menu from opening.</summary>
public sealed class ContextMenuEventArgs : RoutedEventArgs
{
	internal ContextMenuEventArgs(double cursorLeft, double cursorTop)
	{
		CursorLeft = cursorLeft;
		CursorTop = cursorTop;
	}

	public double CursorLeft { get; }

	public double CursorTop { get; }

	public bool Handled { get; set; }
}

public delegate void ContextMenuOpeningEventHandler(object sender, ContextMenuEventArgs e);
