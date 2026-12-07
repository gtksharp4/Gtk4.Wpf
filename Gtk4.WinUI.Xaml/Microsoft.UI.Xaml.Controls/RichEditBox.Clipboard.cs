using Microsoft.UI.Text;
using Windows.Foundation;
using WpfI = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Clipboard events and formatting accelerators of the rich edit box. The events are those of the inner text box (see
/// <see cref="TextBox"/>). Ctrl+B, Ctrl+I and Ctrl+U toggle bold, italic and single underline on the selection unless
/// <see cref="DisabledFormattingAccelerators"/> turns them off. <see cref="ClipboardCopyFormat"/> and
/// <see cref="DesiredCandidateWindowAlignment"/> are stored: the engine's clipboard carries plain text only.
/// </summary>
public partial class RichEditBox
{
	TextControlPasteEventHandler? _paste;
	TypedEventHandler<RichEditBox, TextControlCopyingToClipboardEventArgs>? _copying;
	TypedEventHandler<RichEditBox, TextControlCuttingToClipboardEventArgs>? _cutting;
	ContextMenuOpeningEventHandler? _contextMenuOpening;

	public static DependencyProperty ClipboardCopyFormatProperty { get; } = DependencyProperty.Register(
		nameof(ClipboardCopyFormat), typeof(RichEditClipboardFormat), typeof(RichEditBox),
		new PropertyMetadata(RichEditClipboardFormat.AllFormats));

	public static DependencyProperty DesiredCandidateWindowAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(DesiredCandidateWindowAlignment), typeof(CandidateWindowAlignment), typeof(RichEditBox),
		new PropertyMetadata(CandidateWindowAlignment.Default));

	public static DependencyProperty DisabledFormattingAcceleratorsProperty { get; } = DependencyProperty.Register(
		nameof(DisabledFormattingAccelerators), typeof(DisabledFormattingAccelerators), typeof(RichEditBox),
		new PropertyMetadata(DisabledFormattingAccelerators.None));

	/// <summary>Stored only: GTK does not let the application place the candidate window of an input method.</summary>
	public CandidateWindowAlignment DesiredCandidateWindowAlignment
	{
		get => (CandidateWindowAlignment)GetValue(DesiredCandidateWindowAlignmentProperty);
		set => SetValue(DesiredCandidateWindowAlignmentProperty, value);
	}

	/// <summary>The shortcuts that do not format the selection.</summary>
	public DisabledFormattingAccelerators DisabledFormattingAccelerators
	{
		get => (DisabledFormattingAccelerators)GetValue(DisabledFormattingAcceleratorsProperty);
		set => SetValue(DisabledFormattingAcceleratorsProperty, value);
	}

	/// <summary>Stored only: a copy always puts plain text on the clipboard.</summary>
	public RichEditClipboardFormat ClipboardCopyFormat
	{
		get => (RichEditClipboardFormat)GetValue(ClipboardCopyFormatProperty);
		set => SetValue(ClipboardCopyFormatProperty, value);
	}

	public event TextControlPasteEventHandler Paste
	{
		add => _paste += value;
		remove => _paste -= value;
	}

	public event TypedEventHandler<RichEditBox, TextControlCopyingToClipboardEventArgs> CopyingToClipboard
	{
		add => _copying += value;
		remove => _copying -= value;
	}

	public event TypedEventHandler<RichEditBox, TextControlCuttingToClipboardEventArgs> CuttingToClipboard
	{
		add => _cutting += value;
		remove => _cutting -= value;
	}

	public event ContextMenuOpeningEventHandler ContextMenuOpening
	{
		add => _contextMenuOpening += value;
		remove => _contextMenuOpening -= value;
	}

	void HookClipboard()
	{
		_box.Paste += (s, e) => _paste?.Invoke(this, e);
		_box.CopyingToClipboard += (s, e) => _copying?.Invoke(this, e);
		_box.CuttingToClipboard += (s, e) => _cutting?.Invoke(this, e);
		_box.ContextMenuOpening += (s, e) => _contextMenuOpening?.Invoke(this, e);
		_box.Peer.PreviewKeyDown += (s, e) =>
		{
			if (IsReadOnly || WpfI.Keyboard.Modifiers != WpfI.ModifierKeys.Control)
				return;
			var format = _document.Selection.CharacterFormat;
			if (e.Key == WpfI.Key.B && !Disabled(DisabledFormattingAccelerators.Bold))
				format.Bold = FormatEffect.Toggle;
			else if (e.Key == WpfI.Key.I && !Disabled(DisabledFormattingAccelerators.Italic))
				format.Italic = FormatEffect.Toggle;
			else if (e.Key == WpfI.Key.U && !Disabled(DisabledFormattingAccelerators.Underline))
				format.Underline = format.Underline == UnderlineType.None
					? UnderlineType.Single : UnderlineType.None;
			else
				return;
			e.Handled = true;
		};
	}

	bool Disabled(DisabledFormattingAccelerators accelerator) => (DisabledFormattingAccelerators & accelerator) != 0;
}
