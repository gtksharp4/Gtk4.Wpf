using Windows.Foundation;

namespace Microsoft.UI.Text;

/// <summary>
/// Undo and redo, clipboard queries, point lookup and the display options of the document. They work through the text
/// control that owns the document (see <see cref="RichEditTextDocument"/>); a document without a control has an empty
/// undo history, cannot paste into a read-only text and finds no characters at points.
/// </summary>
public sealed partial class RichEditTextDocument
{
	ITextHost? _host;
	CaretType _caretType;
	float _defaultTabStop = 36f;
	bool _alignmentIncludesTrailingWhitespace;
	bool _ignoreTrailingCharacterSpacing;
	int _displayBatch;

	/// <summary>Ties the document to the control that shows it.</summary>
	internal void AttachHost(ITextHost host) => _host = host;

	/// <summary>The caret kind. Null hides the caret of the control (and keeps it hidden while the control is focused).</summary>
	public CaretType CaretType
	{
		get => _caretType;
		set
		{
			_caretType = value;
			_host?.SetCaretVisible(value != CaretType.Null);
		}
	}

	/// <summary>
	/// Stored only (default 36, points): a GTK text view takes the width of a tab from its own tab array, which the layer
	/// does not set per document.
	/// </summary>
	public float DefaultTabStop
	{
		get => _defaultTabStop;
		set => _defaultTabStop = value;
	}

	/// <summary>Stored only: Pango aligns lines without a trailing-whitespace option.</summary>
	public bool AlignmentIncludesTrailingWhitespace
	{
		get => _alignmentIncludesTrailingWhitespace;
		set => _alignmentIncludesTrailingWhitespace = value;
	}

	/// <summary>Stored only: Pango adds the letter spacing after the last character of a line and has no option against it.</summary>
	public bool IgnoreTrailingCharacterSpacing
	{
		get => _ignoreTrailingCharacterSpacing;
		set => _ignoreTrailingCharacterSpacing = value;
	}

	/// <summary>The most undo steps kept; 0 turns undo off. 100 until the control says otherwise.</summary>
	public uint UndoLimit
	{
		get => _host?.UndoLimit ?? _undoLimit;
		set
		{
			_undoLimit = value;
			if (_host != null)
				_host.UndoLimit = value;
		}
	}

	uint _undoLimit = 100;

	public bool CanUndo() => _host?.CanUndo ?? false;

	public bool CanRedo() => _host?.CanRedo ?? false;

	/// <summary>Undoes the last edit (or group of edits made between BeginUndoGroup and EndUndoGroup); nothing without one.</summary>
	public void Undo()
	{
		if (_host?.CanUndo == true)
			_host.Undo();
	}

	public void Redo()
	{
		if (_host?.CanRedo == true)
			_host.Redo();
	}

	public void ClearUndoRedoHistory() => _host?.ClearUndoRedoHistory();

	/// <summary>Whether the selection is not empty.</summary>
	public bool CanCopy() => Selection.Length > 0;

	/// <summary>Whether the clipboard holds text and the control can be edited.</summary>
	public bool CanPaste() => Selection.CanPaste(0);

	/// <summary>A collapsed range at the character edge nearest to the point (client coordinates of the control).</summary>
	public ITextRange GetRangeFromPoint(Point point, PointOptions options)
	{
		int index = 0;
		_host?.TryGetCharacterIndex(point, out index);
		return GetRange(index, index);
	}

	/// <summary>
	/// Counts a suspension of display updates and returns the count. Nothing is deferred: formats are applied to the
	/// text view as they change, which is cheap, so the count only balances <see cref="ApplyDisplayUpdates"/>.
	/// </summary>
	public int BatchDisplayUpdates() => ++_displayBatch;

	/// <summary>Ends one suspension counted by BatchDisplayUpdates and returns the count that is left.</summary>
	public int ApplyDisplayUpdates() => _displayBatch > 0 ? --_displayBatch : 0;
}
