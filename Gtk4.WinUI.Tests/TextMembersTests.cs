using System;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>Undo, casing, character rectangles, selection colours and the rich edit ranges and document.</summary>
public class TextMembersTests : GtkTestBase
{
	// A change the way the user makes it: through the widget peer, not through Text.
	static void Type(TextBox box, string text) => ((WpfC.TextBox)box.Peer).Text = text;

	static Window Show(UIElement content)
	{
		var window = new Window { NoActivate = true, Content = content };
		window.Activate();
		Assert.True(Pump(() => content.Peer.Widget.IsMapped && content.Peer.Widget.Width > 0), "not laid out");
		TextSettle.Until(() => (content.Peer.Widget.Width, content.Peer.Widget.Height));
		return window;
	}

	void WithClipboard(Action body) => Run(() =>
	{
		var original = Wpf.Clipboard.Backend;
		Wpf.Clipboard.Backend = new Wpf.InMemoryClipboardBackend();
		try { body(); }
		finally { Wpf.Clipboard.Backend = original; }
	});

	[Fact]
	public void Undo_goes_back_one_change_and_Redo_forward_and_both_raise_TextChanged()
	{
		Run(() =>
		{
			var box = new TextBox();
			Assert.False(box.CanUndo);
			Type(box, "one");
			Type(box, "one two");
			Assert.True(box.CanUndo);
			Assert.False(box.CanRedo);
			int changed = 0;
			box.TextChanged += (s, e) => changed++;
			box.Undo();
			Assert.Equal("one", box.Text);
			Assert.True(box.CanRedo);
			Assert.Equal(1, changed);
			box.Redo();
			Assert.Equal("one two", box.Text);
			Assert.False(box.CanRedo);
			Assert.Equal(2, changed);
			box.Undo();
			box.Undo();
			Assert.Equal(string.Empty, box.Text);
			Assert.False(box.CanUndo);
			box.Undo();
			Assert.Equal(string.Empty, box.Text);
		});
	}

	[Fact]
	public void Characters_typed_one_after_another_are_one_step_and_a_space_starts_the_next()
	{
		Run(() =>
		{
			var box = new TextBox();
			foreach (var text in new[] { "h", "he", "hel", "hell", "hello" })
				Type(box, text);
			Type(box, "hello ");
			Type(box, "hello w");
			Type(box, "hello wo");
			box.Undo();
			Assert.Equal("hello ", box.Text);
			box.Undo();
			Assert.Equal("hello", box.Text);
			box.Undo();
			Assert.Equal(string.Empty, box.Text);
			Assert.False(box.CanUndo);
		});
	}

	[Fact]
	public void Setting_Text_in_code_and_ClearUndoRedoHistory_start_a_new_history()
	{
		Run(() =>
		{
			var box = new TextBox();
			Type(box, "typed");
			Assert.True(box.CanUndo);
			box.Text = "from code";
			Assert.False(box.CanUndo);
			Type(box, "from code!");
			box.Undo();
			Assert.True(box.CanRedo);
			box.ClearUndoRedoHistory();
			Assert.False(box.CanUndo);
			Assert.False(box.CanRedo);
		});
	}

	[Fact]
	public void A_new_change_after_Undo_drops_the_redo_steps()
	{
		Run(() =>
		{
			var box = new TextBox();
			Type(box, "a b");
			Type(box, "a b c");
			box.Undo();
			Assert.True(box.CanRedo);
			Type(box, "a b d");
			Assert.False(box.CanRedo);
			box.Undo();
			Assert.Equal("a b", box.Text);
		});
	}

	[Fact]
	public void CharacterCasing_converts_what_the_user_types_but_not_Text_set_in_code()
	{
		Run(() =>
		{
			var box = new TextBox { CharacterCasing = CharacterCasing.Upper };
			Type(box, "Hello");
			Assert.Equal("HELLO", box.Text);
			Assert.Equal("HELLO", ((WpfC.TextBox)box.Peer).Text);
			box.CharacterCasing = CharacterCasing.Lower;
			Type(box, "HELLO World");
			Assert.Equal("hello world", box.Text);
			box.Text = "Code Text";
			Assert.Equal("Code Text", box.Text);
			box.CharacterCasing = CharacterCasing.Normal;
			Type(box, "MiXed");
			Assert.Equal("MiXed", box.Text);
		});
	}

	[Fact]
	public void HorizontalTextAlignment_and_TextAlignment_are_one_setting()
	{
		Run(() =>
		{
			var box = new TextBox();
			Assert.Equal(TextAlignment.Left, box.HorizontalTextAlignment);
			box.HorizontalTextAlignment = TextAlignment.Right;
			Assert.Equal(TextAlignment.Right, box.TextAlignment);
			Assert.Equal(Wpf.TextAlignment.Right, ((WpfC.TextBox)box.Peer).TextAlignment);
			box.TextAlignment = TextAlignment.Center;
			Assert.Equal(TextAlignment.Center, box.HorizontalTextAlignment);
		});
	}

	[Fact]
	public void GetRectFromCharacterIndex_follows_the_characters_of_a_single_line_box()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "Hello world", Width = 300 };
			Assert.Equal(default, box.GetRectFromCharacterIndex(0, false));
			var window = Show(box);
			var first = box.GetRectFromCharacterIndex(0, false);
			var second = box.GetRectFromCharacterIndex(1, false);
			Assert.True(first.Height > 5);
			Assert.True(second.X > first.X);
			Assert.Equal(second.X, box.GetRectFromCharacterIndex(0, true).X, 1);
			Assert.True(box.GetRectFromCharacterIndex(11, false).X > box.GetRectFromCharacterIndex(6, false).X);
			Assert.Equal(box.GetRectFromCharacterIndex(11, false), box.GetRectFromCharacterIndex(99, false));
			Assert.True(first.Y >= 0 && first.Y + first.Height <= box.ActualHeight + 1);
			window.Close();
		});
	}

	[Fact]
	public void GetRectFromCharacterIndex_puts_the_second_line_of_a_multiline_box_below_the_first()
	{
		Run(() =>
		{
			var box = new TextBox { AcceptsReturn = true, Text = "top\nbottom", Width = 200, Height = 100 };
			var window = Show(box);
			var top = box.GetRectFromCharacterIndex(0, false);
			var bottom = box.GetRectFromCharacterIndex(4, false);
			Assert.True(bottom.Y > top.Y + top.Height / 2);
			Assert.Equal(top.X, bottom.X, 1);
			window.Close();
		});
	}

	[Fact]
	public void GetLinguisticAlternativesAsync_gives_an_empty_list()
	{
		Run(() =>
		{
			Assert.Empty(new TextBox().GetLinguisticAlternativesAsync().GetResults());
			Assert.Empty(new RichEditBox().GetLinguisticAlternativesAsync().GetResults());
		});
	}

	[Fact]
	public void The_selection_colours_reach_the_widget_as_valid_CSS()
	{
		Run(() =>
		{
			var box = new TextBox { Text = "Hello world", Width = 300 };
			box.SelectionHighlightColor = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 0, 0));
			box.SelectionHighlightColorWhenNotFocused = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 0, 255));
			var window = Show(box);
			var css = ((WpfC.TextBox)box.Peer).SelectionColorsCss;
			Assert.Contains("rgba(255, 0, 0, 1)", css.Css);
			Assert.Contains("rgba(0, 0, 255, 1)", css.Css);
			Assert.Equal(0, css.ParseErrors);
			box.SelectionHighlightColor = null!;
			Assert.DoesNotContain("rgba(255, 0, 0", css.Css);
			window.Close();
		});
	}
}

public class TextSelectionPixelTests : GtkTestBase
{
	static int Count(TextBox box, Window window, byte r, byte g, byte b)
	{
		var pixels = WidgetPixels.Capture(window.Peer.Widget);
		Assert.True(box.Peer.Widget.ComputeBounds(window.Peer.Widget, out var bounds), "no bounds");
		int count = 0;
		for (int y = (int)bounds.Y; y < Math.Min(pixels.Height, (int)(bounds.Y + bounds.Height)); y++)
			for (int x = (int)bounds.X; x < Math.Min(pixels.Width, (int)(bounds.X + bounds.Width)); x++)
			{
				var p = pixels.At(x, y);
				if (Math.Abs(p.R - r) <= 2 && Math.Abs(p.G - g) <= 2 && Math.Abs(p.B - b) <= 2)
					count++;
			}
		return count;
	}

	static SolidColorBrush Brush(byte r, byte g, byte b) =>
		new SolidColorBrush(Windows.UI.Color.FromArgb(255, r, g, b));

	// Two boxes in a window; the first has all its text selected and the focus is in the first or the second.
	static (TextBox Box, Window Window) Setup(bool focused, Action<TextBox> style, bool multiLine = false)
	{
		var box = new TextBox
		{
			Text = "WWWWWWWWWWWW", Width = 300, HorizontalAlignment = HorizontalAlignment.Left, AcceptsReturn = multiLine,
		};
		// Multi-line: a single-line GTK entry that takes the focus selects its text, and that clears the selection of a text
		// view (and, on Linux, of a single-line box too).
		var other = new TextBox
		{
			Text = "other", Width = 300, HorizontalAlignment = HorizontalAlignment.Left, AcceptsReturn = true,
		};
		style(box);
		var panel = new StackPanel();
		panel.Children.Add(box);
		panel.Children.Add(other);
		var window = new Window { NoActivate = true, Content = panel };
		window.Activate();
		Assert.True(Pump(() => box.Peer.Widget.IsMapped && box.Peer.Widget.Width > 0), "not laid out");
		box.Focus(FocusState.Programmatic);
		Assert.True(Pump(() => box.FocusState != FocusState.Unfocused), "the box did not get the focus");
		box.SelectAll();
		if (!focused)
		{
			other.Focus(FocusState.Programmatic);
			Assert.True(Pump(() => other.FocusState != FocusState.Unfocused && box.FocusState == FocusState.Unfocused),
				"the focus did not move");
		}
		// The selection is drawn in its focused colour only while GTK has the focus in the box, which needs the toplevel
		// to be active; the WinUI FocusState can be set before that.
		var focusedBox = focused ? box : other;
		Assert.True(Pump(() => GtkFocusWithin(focusedBox) && GtkFocusWithin(box) == focused),
			"GTK did not put the focus in the box (is the window active?)");
		TextSettle.Until(() => Signature(box, window));
		return (box, window);
	}

	static bool GtkFocusWithin(TextBox box) => (box.Peer.Widget.StateFlags & Gtk.StateFlags.FocusWithin) != 0;

	// A hash of the pixels of the box: it stops changing when the selection and focus drawing have settled.
	static int Signature(TextBox box, Window window)
	{
		var pixels = WidgetPixels.Capture(window.Peer.Widget);
		if (!box.Peer.Widget.ComputeBounds(window.Peer.Widget, out var bounds))
			return 0;
		var hash = new HashCode();
		for (int y = (int)bounds.Y; y < Math.Min(pixels.Height, (int)(bounds.Y + bounds.Height)); y += 2)
			for (int x = (int)bounds.X; x < Math.Min(pixels.Width, (int)(bounds.X + bounds.Width)); x += 2)
			{
				var p = pixels.At(x, y);
				hash.Add(p.R);
				hash.Add(p.G);
				hash.Add(p.B);
			}
		return hash.ToHashCode();
	}

	[Fact]
	public void SelectionHighlightColorWhenNotFocused_paints_the_selection_of_a_box_without_focus()
	{
		Run(() =>
		{
			var (box, window) = Setup(false, b =>
			{
				b.SelectionHighlightColorWhenNotFocused = Brush(0, 0, 255);
				b.SelectionHighlightColor = Brush(255, 0, 0);
			});
			Assert.True(Count(box, window, 0, 0, 255) > 500, "the unfocused selection colour is not drawn");
			Assert.Equal(0, Count(box, window, 255, 0, 0));
			window.Close();
		});
	}

	[Fact]
	public void SelectionHighlightColor_paints_the_selection_of_the_box_with_focus()
	{
		Run(() =>
		{
			var (box, window) = Setup(true, b =>
			{
				b.SelectionHighlightColorWhenNotFocused = Brush(0, 0, 255);
				b.SelectionHighlightColor = Brush(255, 0, 0);
			});
			Assert.True(Count(box, window, 255, 0, 0) > 500, "the focused selection colour is not drawn");
			Assert.Equal(0, Count(box, window, 0, 0, 255));
			window.Close();
		});
	}


	[Fact]
	public void SelectionHighlightColorWhenNotFocused_paints_the_selection_of_a_multi_line_box_without_focus()
	{
		Run(() =>
		{
			var (box, window) = Setup(false, b =>
			{
				b.SelectionHighlightColorWhenNotFocused = Brush(0, 0, 255);
				b.SelectionHighlightColor = Brush(255, 0, 0);
			}, multiLine: true);
			Assert.True(Count(box, window, 0, 0, 255) > 500, "the unfocused selection colour is not drawn");
			Assert.Equal(0, Count(box, window, 255, 0, 0));
			window.Close();
		});
	}


	[Fact]
	public void RichEditBox_paints_its_unfocused_selection_in_SelectionHighlightColorWhenNotFocused()
	{
		Run(() =>
		{
			var rich = new RichEditBox
			{
				Width = 300, HorizontalAlignment = HorizontalAlignment.Left,
				SelectionHighlightColorWhenNotFocused = Brush(0, 0, 255), SelectionHighlightColor = Brush(255, 0, 0),
			};
			rich.Document.SetText(Microsoft.UI.Text.TextSetOptions.None, "WWWWWWWWWWWW");
			var other = new TextBox { Text = "other", AcceptsReturn = true, Width = 300, HorizontalAlignment = HorizontalAlignment.Left };
			var panel = new StackPanel();
			panel.Children.Add(rich);
			panel.Children.Add(other);
			var window = new Window { NoActivate = true, Content = panel };
			window.Activate();
			Assert.True(Pump(() => rich.Editor.Peer.Widget.IsMapped && rich.Editor.Peer.Widget.Width > 0), "not laid out");
			rich.Focus(FocusState.Programmatic);
			Assert.True(Pump(() => rich.FocusState != FocusState.Unfocused), "the editor did not get the focus");
			rich.Document.Selection.SetRange(0, 12);
			other.Focus(FocusState.Programmatic);
			Assert.True(Pump(() => other.FocusState != FocusState.Unfocused && rich.FocusState == FocusState.Unfocused));
			TextSettle.Until(() => Signature(rich.Editor, window));
			Assert.True(Count(rich.Editor, window, 0, 0, 255) > 500, "the unfocused selection colour is not drawn");
			Assert.Equal(0, Count(rich.Editor, window, 255, 0, 0));
			window.Close();
		});
	}
	[Fact]
	public void SelectionHighlightColor_paints_the_selection_of_a_multi_line_box_with_focus()
	{
		Run(() =>
		{
			var (box, window) = Setup(true, b =>
			{
				b.SelectionHighlightColorWhenNotFocused = Brush(0, 0, 255);
				b.SelectionHighlightColor = Brush(255, 0, 0);
			}, multiLine: true);
			Assert.True(Count(box, window, 255, 0, 0) > 500, "the focused selection colour is not drawn");
			Assert.Equal(0, Count(box, window, 0, 0, 255));
			window.Close();
		});
	}
	[Fact]
	public void Setting_only_the_focused_colour_leaves_the_unfocused_selection_to_the_theme()
	{
		Run(() =>
		{
			var (box, window) = Setup(false, b => b.SelectionHighlightColor = Brush(255, 0, 0));
			Assert.Equal(0, Count(box, window, 255, 0, 0));
			window.Close();
		});
	}

	[Fact]
	public void Clearing_a_colour_gives_the_selection_back_to_the_theme()
	{
		Run(() =>
		{
			var (box, window) = Setup(true, b => b.SelectionHighlightColor = Brush(255, 0, 0));
			Assert.True(Count(box, window, 255, 0, 0) > 500);
			box.SelectionHighlightColor = null!;
			Assert.True(Pump(() => ((WpfC.TextBox)box.Peer).SelectionColorsCss.Css.Length == 0), "colours still set");
			TextSettle.Until(() => Signature(box, window));
			Assert.Equal(0, Count(box, window, 255, 0, 0));
			window.Close();
		});
	}
}
