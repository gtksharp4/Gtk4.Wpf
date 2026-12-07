using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using WpfC = System.Windows.Controls;
using WpfI = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Undo and redo, character casing, the rectangle of a character and the descriptive and styling members of the
/// TextBox. Undo keeps the texts the box had before each change the user made (a run of typed characters is one step);
/// a change made by setting Text in code starts a new history. Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z undo and redo in an
/// editable box.
/// </summary>
public partial class TextBox
{
	readonly TextUndoHistory _history = new TextUndoHistory();
	bool _historyApplying;
	bool _recordingUserChange;

	public static DependencyProperty CanRedoProperty { get; } = DependencyProperty.Register(
		nameof(CanRedo), typeof(bool), typeof(TextBox), new PropertyMetadata(false));

	public static DependencyProperty CanUndoProperty { get; } = DependencyProperty.Register(
		nameof(CanUndo), typeof(bool), typeof(TextBox), new PropertyMetadata(false));

	public static DependencyProperty CharacterCasingProperty { get; } = DependencyProperty.Register(
		nameof(CharacterCasing), typeof(CharacterCasing), typeof(TextBox), new PropertyMetadata(CharacterCasing.Normal));

	public static DependencyProperty DescriptionProperty { get; } = DependencyProperty.Register(
		nameof(Description), typeof(object), typeof(TextBox), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(TextBox), new PropertyMetadata(null!));

	public static DependencyProperty HorizontalTextAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalTextAlignment), typeof(TextAlignment), typeof(TextBox), new PropertyMetadata(TextAlignment.Left));

	public static DependencyProperty IsColorFontEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsColorFontEnabled), typeof(bool), typeof(TextBox), new PropertyMetadata(true));

	public static DependencyProperty IsSpellCheckEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsSpellCheckEnabled), typeof(bool), typeof(TextBox), new PropertyMetadata(true));

	public static DependencyProperty IsTextPredictionEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTextPredictionEnabled), typeof(bool), typeof(TextBox), new PropertyMetadata(true));

	public static DependencyProperty PreventKeyboardDisplayOnProgrammaticFocusProperty { get; } =
		DependencyProperty.Register(nameof(PreventKeyboardDisplayOnProgrammaticFocus), typeof(bool), typeof(TextBox),
			new PropertyMetadata(false));

	public static DependencyProperty ProofingMenuFlyoutProperty { get; } = DependencyProperty.Register(
		nameof(ProofingMenuFlyout), typeof(FlyoutBase), typeof(TextBox), new PropertyMetadata(null!));

	public static DependencyProperty SelectionFlyoutProperty { get; } = DependencyProperty.Register(
		nameof(SelectionFlyout), typeof(FlyoutBase), typeof(TextBox), new PropertyMetadata(null!));

	public static DependencyProperty SelectionHighlightColorProperty { get; } = DependencyProperty.Register(
		nameof(SelectionHighlightColor), typeof(SolidColorBrush), typeof(TextBox), new PropertyMetadata(null!));

	public static DependencyProperty SelectionHighlightColorWhenNotFocusedProperty { get; } = DependencyProperty.Register(
		nameof(SelectionHighlightColorWhenNotFocused), typeof(SolidColorBrush), typeof(TextBox),
		new PropertyMetadata(null!));

	public static DependencyProperty TextReadingOrderProperty { get; } = DependencyProperty.Register(
		nameof(TextReadingOrder), typeof(TextReadingOrder), typeof(TextBox),
		new PropertyMetadata(TextReadingOrder.Default));

	/// <summary>Whether there is a step to redo.</summary>
	public bool CanRedo => (bool)GetValue(CanRedoProperty);

	/// <summary>Whether there is a step to undo.</summary>
	public bool CanUndo => (bool)GetValue(CanUndoProperty);

	/// <summary>The case the text the user types or pastes is converted to; text set in code is not converted.</summary>
	public CharacterCasing CharacterCasing
	{
		get => (CharacterCasing)GetValue(CharacterCasingProperty);
		set => SetValue(CharacterCasingProperty, value);
	}

	/// <summary>Stored; drawn by a ControlTemplate that binds to it, as the Header is.</summary>
	public object Description
	{
		get => GetValue(DescriptionProperty);
		set => SetValue(DescriptionProperty, value);
	}

	/// <summary>Stored; drawn by a ControlTemplate that binds to it, as the Header is.</summary>
	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	/// <summary>The same setting as <see cref="TextAlignment"/>: setting one sets the other.</summary>
	public TextAlignment HorizontalTextAlignment
	{
		get => (TextAlignment)GetValue(HorizontalTextAlignmentProperty);
		set => SetValue(HorizontalTextAlignmentProperty, value);
	}

	/// <summary>Stored only: Pango draws colour glyphs when the font has them and has no switch against it.</summary>
	public bool IsColorFontEnabled
	{
		get => (bool)GetValue(IsColorFontEnabledProperty);
		set => SetValue(IsColorFontEnabledProperty, value);
	}

	/// <summary>Stored only: GTK 4 has no spell checker for its text widgets, so no misspelling is ever marked.</summary>
	public bool IsSpellCheckEnabled
	{
		get => (bool)GetValue(IsSpellCheckEnabledProperty);
		set => SetValue(IsSpellCheckEnabledProperty, value);
	}

	/// <summary>Stored only: there is no text prediction service.</summary>
	public bool IsTextPredictionEnabled
	{
		get => (bool)GetValue(IsTextPredictionEnabledProperty);
		set => SetValue(IsTextPredictionEnabledProperty, value);
	}

	/// <summary>Stored only: the layer opens no on-screen keyboard, so there is none to keep closed.</summary>
	public bool PreventKeyboardDisplayOnProgrammaticFocus
	{
		get => (bool)GetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty);
		set => SetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty, value);
	}

	/// <summary>
	/// Always null: it is the flyout for a misspelled word, and the layer marks none (see
	/// <see cref="IsSpellCheckEnabled"/>). In the real control the property is read-only too.
	/// </summary>
	public FlyoutBase ProofingMenuFlyout => (FlyoutBase)GetValue(ProofingMenuFlyoutProperty);

	/// <summary>Stored only: the real control shows it when text is selected by touch, which the layer has no input for.</summary>
	public FlyoutBase SelectionFlyout
	{
		get => (FlyoutBase)GetValue(SelectionFlyoutProperty);
		set => SetValue(SelectionFlyoutProperty, value);
	}

	/// <summary>The colour of the selection while the box has focus; null is the theme colour.</summary>
	public SolidColorBrush SelectionHighlightColor
	{
		get => (SolidColorBrush)GetValue(SelectionHighlightColorProperty);
		set => SetValue(SelectionHighlightColorProperty, value);
	}

	/// <summary>The colour of the selection while the box does not have focus; null is the theme colour.</summary>
	public SolidColorBrush SelectionHighlightColorWhenNotFocused
	{
		get => (SolidColorBrush)GetValue(SelectionHighlightColorWhenNotFocusedProperty);
		set => SetValue(SelectionHighlightColorWhenNotFocusedProperty, value);
	}

	/// <summary>Stored only: a GTK entry finds the direction of its text itself, from the first strong character.</summary>
	public TextReadingOrder TextReadingOrder
	{
		get => (TextReadingOrder)GetValue(TextReadingOrderProperty);
		set => SetValue(TextReadingOrderProperty, value);
	}

	/// <summary>Goes back one step; nothing when there is none.</summary>
	public void Undo()
	{
		if (!_history.CanUndo)
			return;
		ApplyHistoryText(_history.Undo(Text));
	}

	/// <summary>Goes forward one step that Undo went back from.</summary>
	public void Redo()
	{
		if (!_history.CanRedo)
			return;
		ApplyHistoryText(_history.Redo(Text));
	}

	public void ClearUndoRedoHistory()
	{
		_history.Clear();
		UpdateUndoState();
	}

	/// <summary>
	/// The rectangle of the character at <paramref name="charIndex"/> in the box, from its top left corner: zero wide, at
	/// the leading edge of the character, or at its trailing edge with <paramref name="trailingEdge"/>. An index
	/// past the end gives the end of the text. Empty until the box has been shown (the layout comes from the widget).
	/// </summary>
	public Rect GetRectFromCharacterIndex(int charIndex, bool trailingEdge)
	{
		int length = Text.Length;
		charIndex = Math.Max(0, Math.Min(charIndex, length));
		if (!((WpfC.TextBox)Peer).TryGetCharacterRect(charIndex, out var rect, out _))
			return default;
		return new Rect(trailingEdge ? rect.X + rect.Width : rect.X, rect.Y, 0, rect.Height);
	}

	/// <summary>No linguistic service exists on GTK: the list is always empty.</summary>
	public IAsyncOperation<IReadOnlyList<string>> GetLinguisticAlternativesAsync() =>
		Task.FromResult<IReadOnlyList<string>>(new List<string>()).AsAsyncOperation();

	void InitMembers()
	{
		((WpfC.TextBox)Peer).PreviewKeyDown += OnUndoKey;
	}

	void OnUndoKey(object sender, WpfI.KeyEventArgs e)
	{
		if (IsReadOnly || (WpfI.Keyboard.Modifiers & WpfI.ModifierKeys.Control) == 0)
			return;
		bool shift = (WpfI.Keyboard.Modifiers & WpfI.ModifierKeys.Shift) != 0;
		if (e.Key == WpfI.Key.Z && !shift) Undo();
		else if (e.Key == WpfI.Key.Y || (e.Key == WpfI.Key.Z && shift)) Redo();
		else return;
		e.Handled = true;
	}

	void UpdateUndoState()
	{
		SetValue(CanUndoProperty, _history.CanUndo);
		SetValue(CanRedoProperty, _history.CanRedo);
	}

	// Puts a text of the history in the box and the caret after the part that differs.
	void ApplyHistoryText(string text)
	{
		string old = Text;
		int prefix = 0;
		int max = Math.Min(old.Length, text.Length);
		while (prefix < max && old[prefix] == text[prefix])
			prefix++;
		int suffix = 0;
		while (suffix < max - prefix && old[old.Length - 1 - suffix] == text[text.Length - 1 - suffix])
			suffix++;
		_historyApplying = true;
		try { SetValue(TextProperty, text); }
		finally { _historyApplying = false; }
		((WpfC.TextBox)Peer).Select(text.Length - suffix, 0);
		UpdateUndoState();
	}

	// The text of a change the user made: its casing, and a step in the history.
	string OnUserTextChange(WpfC.TextBox peer, string text)
	{
		string cased = ApplyCasing(text);
		if (cased != text)
		{
			int caret = peer.SelectionStart;
			Push(peer, cased);
			peer.Select(Math.Min(caret, cased.Length), 0);
			text = cased;
		}
		_history.Record(Text, text);
		return text;
	}

	string ApplyCasing(string text) => CharacterCasing switch
	{
		CharacterCasing.Upper => text.ToUpperInvariant(),
		CharacterCasing.Lower => text.ToLowerInvariant(),
		_ => text,
	};

	// A change of Text made in code is not a step: the history starts again.
	void OnCodeTextChange()
	{
		if (_historyApplying || _recordingUserChange)
			return;
		_history.Clear();
		UpdateUndoState();
	}

	void ApplyMembersToPeer(DependencyProperty dp, object? value)
	{
		if (dp == TextAlignmentProperty && HorizontalTextAlignment != (TextAlignment)value!)
			HorizontalTextAlignment = (TextAlignment)value!;
		else if (dp == SelectionHighlightColorProperty || dp == SelectionHighlightColorWhenNotFocusedProperty)
			((WpfC.TextBox)Peer).SetSelectionColors(
				SelectionRgba(SelectionHighlightColor), SelectionRgba(SelectionHighlightColorWhenNotFocused));
		else if (dp == HorizontalTextAlignmentProperty && TextAlignment != (TextAlignment)value!)
			TextAlignment = (TextAlignment)value!;
	}

	internal static Gdk.RGBA? SelectionRgba(SolidColorBrush? brush) => brush?.ToWpf()?.ToGdkRgba();

	/// <summary>The text the box would show for <paramref name="text"/> (used by tests of casing and by RichEditBox).</summary>
	internal string CasedText(string text) => ApplyCasing(text);

	// ITextHost services of a RichEditBox editor.
	internal bool TryGetCharacterRect(int index, out Rect rect, out double baseline)
	{
		var peer = (WpfC.TextBox)Peer;
		if (peer.TryGetCharacterRect(Math.Max(0, Math.Min(index, Text.Length)), out var r, out baseline))
		{
			rect = new Rect(r.X, r.Y, r.Width, r.Height);
			return true;
		}
		rect = default;
		return false;
	}

	internal bool TryGetCharacterIndex(Point point, out int index) =>
		((WpfC.TextBox)Peer).TryGetCharacterIndex(new global::System.Windows.Point(point.X, point.Y), out index);

	internal bool ScrollToCharacter(int index) => ((WpfC.TextBox)Peer).ScrollToCharacter(index);

	/// <summary>Sets the text as an edit of the document: a step of the history, not a new history.</summary>
	internal void SetTextRecorded(string text)
	{
		text ??= string.Empty;
		if (text == Text)
			return;
		_history.Record(Text, text, false);
		_recordingUserChange = true;
		try { Text = text; }
		finally { _recordingUserChange = false; }
		UpdateUndoState();
	}

	internal TextUndoHistory History => _history;

	internal void UndoStateChanged() => UpdateUndoState();
}
