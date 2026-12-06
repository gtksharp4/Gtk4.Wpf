namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Paste and context menu events of the password box. Paste is raised for Ctrl+V and Shift+Insert before the widget
/// pastes; Handled stops it. <see cref="PasteFromClipboard"/> appends the first line of the clipboard text to the
/// password (the engine's password entry exposes no caret or selection to insert at) and raises no event.
/// </summary>
public sealed partial class PasswordBox
{
	TextControlPasteEventHandler? _paste;
	ContextMenuOpeningEventHandler? _contextMenuOpening;

	public static DependencyProperty CanPasteClipboardContentProperty { get; } = DependencyProperty.Register(
		nameof(CanPasteClipboardContent), typeof(bool), typeof(PasswordBox), new PropertyMetadata(false));

	/// <summary>Whether the clipboard holds text; read from the clipboard on each call.</summary>
	public bool CanPasteClipboardContent
	{
		get
		{
			bool can = global::System.Windows.Clipboard.ContainsText();
			SetValue(CanPasteClipboardContentProperty, can);
			return can;
		}
	}

	/// <summary>Raised before the clipboard text is pasted; Handled stops the paste.</summary>
	public event TextControlPasteEventHandler Paste
	{
		add => _paste += value;
		remove => _paste -= value;
	}

	/// <summary>Raised when the context menu is about to open at the pointer; Handled keeps it from opening.</summary>
	public event ContextMenuOpeningEventHandler ContextMenuOpening
	{
		add => _contextMenuOpening += value;
		remove => _contextMenuOpening -= value;
	}

	public void PasteFromClipboard()
	{
		if (!global::System.Windows.Clipboard.ContainsText())
			return;
		string text = global::System.Windows.Clipboard.GetText();
		int eol = text.IndexOfAny(new[] { '\r', '\n' });
		if (eol >= 0)
			text = text.Substring(0, eol);
		Password += text;
	}

	void HookClipboard() => TextClipboardHooks.Hook(Peer, action =>
	{
		if (action != ClipboardKeyAction.Paste)
			return false;
		var args = new TextControlPasteEventArgs();
		_paste?.Invoke(this, args);
		return args.Handled;
	}, (left, top) =>
	{
		if (_contextMenuOpening == null)
			return false;
		var args = new ContextMenuEventArgs(left, top) { OriginalSource = this };
		_contextMenuOpening(this, args);
		return args.Handled;
	});
}
