using Windows.Foundation;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Clipboard events of the text box. Paste, CopyingToClipboard and CuttingToClipboard are raised for the clipboard
/// keys (Ctrl+V / Shift+Insert, Ctrl+C / Ctrl+Insert, Ctrl+X / Shift+Delete) and for the Cut, Copy and Paste commands of
/// <see cref="TextCommandBarFlyout"/>, before the action; a handler that sets Handled stops it. The methods
/// <see cref="PasteFromClipboard"/>, <see cref="CopySelectionToClipboard"/> and <see cref="CutSelectionToClipboard"/>
/// act directly and raise no event.
/// </summary>
public partial class TextBox
{
	TextControlPasteEventHandler? _paste;
	TypedEventHandler<TextBox, TextControlCopyingToClipboardEventArgs>? _copying;
	TypedEventHandler<TextBox, TextControlCuttingToClipboardEventArgs>? _cutting;
	ContextMenuOpeningEventHandler? _contextMenuOpening;

	public static DependencyProperty CanPasteClipboardContentProperty { get; } = DependencyProperty.Register(
		nameof(CanPasteClipboardContent), typeof(bool), typeof(TextBox), new PropertyMetadata(false));

	public static DependencyProperty DesiredCandidateWindowAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(DesiredCandidateWindowAlignment), typeof(CandidateWindowAlignment), typeof(TextBox),
		new PropertyMetadata(CandidateWindowAlignment.Default));

	/// <summary>
	/// Whether the clipboard holds text this box would take: false when the box is read only. The value is read from
	/// the clipboard on each call; the dependency property is refreshed by it but not by clipboard changes.
	/// </summary>
	public bool CanPasteClipboardContent
	{
		get
		{
			bool can = !IsReadOnly && global::System.Windows.Clipboard.ContainsText();
			SetValue(CanPasteClipboardContentProperty, can);
			return can;
		}
	}

	/// <summary>Stored only: GTK does not let the application place the candidate window of an input method.</summary>
	public CandidateWindowAlignment DesiredCandidateWindowAlignment
	{
		get => (CandidateWindowAlignment)GetValue(DesiredCandidateWindowAlignmentProperty);
		set => SetValue(DesiredCandidateWindowAlignmentProperty, value);
	}

	/// <summary>Raised before the clipboard text is pasted; Handled stops the paste.</summary>
	public event TextControlPasteEventHandler Paste
	{
		add => _paste += value;
		remove => _paste -= value;
	}

	/// <summary>Raised before the selection is copied; Handled stops the copy.</summary>
	public event TypedEventHandler<TextBox, TextControlCopyingToClipboardEventArgs> CopyingToClipboard
	{
		add => _copying += value;
		remove => _copying -= value;
	}

	/// <summary>Raised before the selection is cut; Handled stops the cut.</summary>
	public event TypedEventHandler<TextBox, TextControlCuttingToClipboardEventArgs> CuttingToClipboard
	{
		add => _cutting += value;
		remove => _cutting -= value;
	}

	/// <summary>Raised when the context menu is about to open at the pointer; Handled keeps it from opening.</summary>
	public event ContextMenuOpeningEventHandler ContextMenuOpening
	{
		add => _contextMenuOpening += value;
		remove => _contextMenuOpening -= value;
	}

	/// <summary>Replaces the selection with the clipboard text; nothing happens when read only or empty.</summary>
	public void PasteFromClipboard() => ((WpfC.TextBox)Peer).Paste();

	public void CopySelectionToClipboard() => ((WpfC.TextBox)Peer).Copy();

	public void CutSelectionToClipboard() => ((WpfC.TextBox)Peer).Cut();

	void HookClipboard() => TextClipboardHooks.Hook(Peer, RaiseClipboard, RaiseContextMenu);

	// True when a handler cancelled the action.
	bool RaiseClipboard(ClipboardKeyAction action)
	{
		switch (action)
		{
			case ClipboardKeyAction.Paste:
				var paste = new TextControlPasteEventArgs();
				_paste?.Invoke(this, paste);
				return paste.Handled;
			case ClipboardKeyAction.Copy:
				var copy = new TextControlCopyingToClipboardEventArgs();
				_copying?.Invoke(this, copy);
				return copy.Handled;
			case ClipboardKeyAction.Cut:
				var cut = new TextControlCuttingToClipboardEventArgs();
				_cutting?.Invoke(this, cut);
				return cut.Handled;
			default:
				return false;
		}
	}

	bool RaiseContextMenu(double left, double top)
	{
		if (_contextMenuOpening == null)
			return false;
		var args = new ContextMenuEventArgs(left, top) { OriginalSource = this };
		_contextMenuOpening(this, args);
		return args.Handled;
	}

	/// <summary>A command a user chose in a flyout: the clipboard event first, then the action (None is Select All).</summary>
	internal void UserClipboardCommand(ClipboardKeyAction action)
	{
		if (RaiseClipboard(action))
			return;
		switch (action)
		{
			case ClipboardKeyAction.Paste: PasteFromClipboard(); break;
			case ClipboardKeyAction.Copy: CopySelectionToClipboard(); break;
			case ClipboardKeyAction.Cut: CutSelectionToClipboard(); break;
			default: SelectAll(); break;
		}
	}
}
