using System;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;

namespace Gtk4.WinUI.Tests;

/// <summary>Paste, copy, cut and context menu events of the text controls, on the in-process clipboard.</summary>
public class TextClipboardEventTests : GtkTestBase
{
	const uint KeyC = 0x63, KeyV = 0x76, KeyX = 0x78, KeyB = 0x62, KeyI = 0x69, KeyU = 0x75;
	const uint KeyInsert = 0xff63, KeyDelete = 0xffff;
	const Gdk.ModifierType Ctrl = Gdk.ModifierType.ControlMask;
	const Gdk.ModifierType Shift = Gdk.ModifierType.ShiftMask;

	static bool Press(UIElement element, uint keyval, Gdk.ModifierType state) =>
		element.Peer.DispatchGtkKeyPressed(keyval, state, Environment.TickCount);

	void WithClipboard(Action body) => Run(() =>
	{
		var original = Wpf.Clipboard.Backend;
		Wpf.Clipboard.Backend = new Wpf.InMemoryClipboardBackend();
		try { body(); }
		finally { Wpf.Clipboard.Backend = original; }
	});

	[Fact]
	public void Ctrl_V_and_Shift_Insert_raise_Paste_and_Handled_reports_the_key_as_taken()
	{
		WithClipboard(() =>
		{
			var box = new TextBox();
			int pastes = 0;
			bool handle = false;
			box.Paste += (s, e) =>
			{
				Assert.Same(box, s);
				pastes++;
				e.Handled = handle;
			};
			Assert.False(Press(box, KeyV, Ctrl));
			Assert.Equal(1, pastes);
			Assert.False(Press(box, KeyInsert, Shift));
			Assert.Equal(2, pastes);
			handle = true;
			Assert.True(Press(box, KeyV, Ctrl));
			Assert.True(Press(box, KeyInsert, Shift));
			Assert.Equal(4, pastes);
			Assert.False(Press(box, KeyV, 0));
			Assert.False(Press(box, KeyV, Ctrl | Shift));
			Assert.Equal(4, pastes);
		});
	}

	[Fact]
	public void Copy_and_cut_keys_raise_their_events_and_Handled_cancels_them()
	{
		WithClipboard(() =>
		{
			var box = new TextBox { Text = "hello" };
			int copies = 0, cuts = 0;
			bool handle = false;
			box.CopyingToClipboard += (s, e) => { copies++; e.Handled = handle; };
			box.CuttingToClipboard += (s, e) => { cuts++; e.Handled = handle; };
			Assert.False(Press(box, KeyC, Ctrl));
			Assert.False(Press(box, KeyInsert, Ctrl));
			Assert.False(Press(box, KeyX, Ctrl));
			Assert.False(Press(box, KeyDelete, Shift));
			Assert.Equal((2, 2), (copies, cuts));
			handle = true;
			Assert.True(Press(box, KeyC, Ctrl));
			Assert.True(Press(box, KeyX, Ctrl));
			Assert.Equal((3, 3), (copies, cuts));
		});
	}

	[Fact]
	public void The_methods_copy_cut_and_paste_through_the_clipboard_without_raising_events()
	{
		WithClipboard(() =>
		{
			var box = new TextBox { Text = "abcdef" };
			int raised = 0;
			box.Paste += (s, e) => raised++;
			box.CopyingToClipboard += (s, e) => raised++;
			box.CuttingToClipboard += (s, e) => raised++;
			Assert.False(box.CanPasteClipboardContent);
			box.Select(1, 2);
			box.CopySelectionToClipboard();
			Assert.True(box.CanPasteClipboardContent);
			Assert.Equal("bc", Wpf.Clipboard.GetText());
			box.Select(4, 2);
			box.CutSelectionToClipboard();
			Assert.Equal("abcd", box.Text);
			Assert.Equal("ef", Wpf.Clipboard.GetText());
			box.Select(0, 1);
			box.PasteFromClipboard();
			Assert.Equal("efbcd", box.Text);
			box.IsReadOnly = true;
			Assert.False(box.CanPasteClipboardContent);
			Assert.Equal(0, raised);
		});
	}

	[Fact]
	public void The_flyout_commands_raise_the_events_and_honour_Handled()
	{
		WithClipboard(() =>
		{
			var box = new TextBox { Text = "abc" };
			Wpf.Clipboard.SetText("XY");
			bool handle = true;
			box.Paste += (s, e) => e.Handled = handle;
			box.Select(0, 3);
			box.UserClipboardCommand(ClipboardKeyAction.Paste);
			Assert.Equal("abc", box.Text);
			handle = false;
			box.UserClipboardCommand(ClipboardKeyAction.Paste);
			Assert.Equal("XY", box.Text);
		});
	}

	[Fact]
	public void ContextMenuOpening_carries_the_cursor_position_and_Handled_is_visible_to_the_handler()
	{
		Run(() =>
		{
			var box = new TextBox();
			ContextMenuEventArgs? seen = null;
			box.ContextMenuOpening += (s, e) => { seen = e; e.Handled = true; };
			box.Peer.OnContextMenuRequested(new Wpf.Point(12, 34));
			Assert.NotNull(seen);
			Assert.Equal((12.0, 34.0), (seen!.CursorLeft, seen.CursorTop));
			Assert.Same(box, seen.OriginalSource);
		});
	}

	[Fact]
	public void PasswordBox_raises_Paste_for_the_keys_and_pastes_the_first_line()
	{
		WithClipboard(() =>
		{
			var box = new PasswordBox { Password = "ab" };
			int pastes = 0;
			box.Paste += (s, e) => { pastes++; e.Handled = pastes > 1; };
			Assert.False(Press(box, KeyV, Ctrl));
			Assert.True(Press(box, KeyV, Ctrl));
			Assert.Equal(2, pastes);
			Assert.False(box.CanPasteClipboardContent);
			Wpf.Clipboard.SetText("cd\r\nef");
			Assert.True(box.CanPasteClipboardContent);
			box.PasteFromClipboard();
			Assert.Equal("abcd", box.Password);
			bool opened = false;
			box.ContextMenuOpening += (s, e) => opened = true;
			box.Peer.OnContextMenuRequested(new Wpf.Point(1, 2));
			Assert.True(opened);
		});
	}

	[Fact]
	public void RichEditBox_forwards_the_events_with_itself_as_the_sender()
	{
		WithClipboard(() =>
		{
			var box = new RichEditBox();
			object? pasteSender = null, copySender = null, cutSender = null, menuSender = null;
			box.Paste += (s, e) => { pasteSender = s; e.Handled = true; };
			box.CopyingToClipboard += (s, e) => copySender = s;
			box.CuttingToClipboard += (s, e) => cutSender = s;
			box.ContextMenuOpening += (s, e) => menuSender = s;
			Assert.True(Press(box.Editor, KeyV, Ctrl));
			Press(box.Editor, KeyC, Ctrl);
			Press(box.Editor, KeyX, Ctrl);
			box.Editor.Peer.OnContextMenuRequested(new Wpf.Point(1, 2));
			Assert.Same(box, pasteSender);
			Assert.Same(box, copySender);
			Assert.Same(box, cutSender);
			Assert.Same(box, menuSender);
		});
	}

	[Fact]
	public void RichEditBox_formatting_accelerators_toggle_the_selection_unless_disabled()
	{
		Run(() =>
		{
			var box = new RichEditBox();
			box.Document.SetText(TextSetOptions.None, "format me");
			box.Document.Selection.SetRange(0, 6);
			var format = box.Document.Selection.CharacterFormat;
			Assert.True(Press(box.Editor, KeyB, Ctrl));
			Assert.Equal(FormatEffect.On, format.Bold);
			Assert.True(Press(box.Editor, KeyB, Ctrl));
			Assert.Equal(FormatEffect.Off, format.Bold);
			Assert.True(Press(box.Editor, KeyI, Ctrl));
			Assert.Equal(FormatEffect.On, format.Italic);
			Assert.True(Press(box.Editor, KeyU, Ctrl));
			Assert.Equal(UnderlineType.Single, format.Underline);
			Assert.True(Press(box.Editor, KeyU, Ctrl));
			Assert.Equal(UnderlineType.None, format.Underline);

			box.DisabledFormattingAccelerators = DisabledFormattingAccelerators.Bold | DisabledFormattingAccelerators.Underline;
			Assert.False(Press(box.Editor, KeyB, Ctrl));
			Assert.Equal(FormatEffect.Off, format.Bold);
			Assert.False(Press(box.Editor, KeyU, Ctrl));
			Assert.Equal(UnderlineType.None, format.Underline);
			Assert.True(Press(box.Editor, KeyI, Ctrl));
			Assert.Equal(FormatEffect.Off, format.Italic);

			box.DisabledFormattingAccelerators = DisabledFormattingAccelerators.All;
			Assert.False(Press(box.Editor, KeyI, Ctrl));
			box.DisabledFormattingAccelerators = DisabledFormattingAccelerators.None;
			box.IsReadOnly = true;
			Assert.False(Press(box.Editor, KeyB, Ctrl));
		});
	}

	[Fact]
	public void Candidate_alignment_and_clipboard_format_are_stored()
	{
		Run(() =>
		{
			var rich = new RichEditBox { DesiredCandidateWindowAlignment = CandidateWindowAlignment.BottomEdge };
			rich.ClipboardCopyFormat = RichEditClipboardFormat.PlainText;
			Assert.Equal(CandidateWindowAlignment.BottomEdge, rich.DesiredCandidateWindowAlignment);
			Assert.Equal(RichEditClipboardFormat.PlainText, rich.ClipboardCopyFormat);
			var box = new TextBox();
			Assert.Equal(CandidateWindowAlignment.Default, box.DesiredCandidateWindowAlignment);
			box.DesiredCandidateWindowAlignment = CandidateWindowAlignment.BottomEdge;
			Assert.Equal(CandidateWindowAlignment.BottomEdge, box.DesiredCandidateWindowAlignment);
		});
	}
}
