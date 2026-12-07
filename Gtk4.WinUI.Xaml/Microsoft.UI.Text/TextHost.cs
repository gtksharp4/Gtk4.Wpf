using Windows.Foundation;

namespace Microsoft.UI.Text;

/// <summary>
/// What a text control gives its document beyond the plain text: where characters are drawn, scrolling, the undo history
/// and whether the text can be changed. Positions are in the client coordinates of the control.
/// </summary>
interface ITextHost
{
	bool IsReadOnly { get; }

	bool TryGetCharacterRect(int index, out Rect rect, out double baseline);

	bool TryGetCharacterIndex(Point point, out int index);

	bool ScrollIntoView(int index);

	bool CanUndo { get; }

	bool CanRedo { get; }

	void Undo();

	void Redo();

	void ClearUndoRedoHistory();

	void BeginUndoGroup();

	void EndUndoGroup();

	uint UndoLimit { get; set; }

	/// <summary>Sets whether the caret is drawn (CaretType.Null hides it).</summary>
	void SetCaretVisible(bool visible);
}
