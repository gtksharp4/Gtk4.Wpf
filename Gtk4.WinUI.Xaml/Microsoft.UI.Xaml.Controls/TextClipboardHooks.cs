using System;
using Wpf = System.Windows;
using WpfI = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>What a key press asks of a text control's clipboard.</summary>
enum ClipboardKeyAction
{
	None,
	Copy,
	Cut,
	Paste,
}

static class TextClipboardHooks
{
	/// <summary>Ctrl+C or Ctrl+Insert copy, Ctrl+X or Shift+Delete cut, Ctrl+V or Shift+Insert paste.</summary>
	internal static ClipboardKeyAction Classify(WpfI.Key key, WpfI.ModifierKeys modifiers)
	{
		bool ctrl = (modifiers & WpfI.ModifierKeys.Control) != 0 && (modifiers & WpfI.ModifierKeys.Shift) == 0
			&& (modifiers & WpfI.ModifierKeys.Alt) == 0;
		bool shift = (modifiers & WpfI.ModifierKeys.Shift) != 0 && (modifiers & WpfI.ModifierKeys.Control) == 0
			&& (modifiers & WpfI.ModifierKeys.Alt) == 0;
		if (ctrl && key == WpfI.Key.C || ctrl && key == WpfI.Key.Insert)
			return ClipboardKeyAction.Copy;
		if (ctrl && key == WpfI.Key.X || shift && key == WpfI.Key.Delete)
			return ClipboardKeyAction.Cut;
		if (ctrl && key == WpfI.Key.V || shift && key == WpfI.Key.Insert)
			return ClipboardKeyAction.Paste;
		return ClipboardKeyAction.None;
	}

	/// <summary>
	/// Raises the WinUI events before the engine's text widget acts on a clipboard key; a handled event marks the key
	/// handled, which keeps it from the widget.
	/// </summary>
	internal static void Hook(Wpf.FrameworkElement peer, Func<ClipboardKeyAction, bool> raise,
		Func<double, double, bool> contextMenu)
	{
		peer.PreviewKeyDown += (s, e) =>
		{
			var action = Classify(e.Key, WpfI.Keyboard.Modifiers);
			if (action != ClipboardKeyAction.None && raise(action))
				e.Handled = true;
		};
		peer.ContextMenuOpening += (s, e) =>
		{
			if (ReferenceEquals(e.OriginalSource, peer) && contextMenu(e.CursorLeft, e.CursorTop))
				e.Handled = true;
		};
	}
}
