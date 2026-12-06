using Microsoft.UI.Xaml.Documents;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The text positions and the selection of the RichTextBlock. The selection is a model only: it is not drawn and the
/// pointer cannot change it (see <see cref="Microsoft.UI.Xaml.Documents.TextPointer"/> for the offsets).
/// </summary>
public sealed partial class RichTextBlock
{
	TextSelectionState? _selection;
	RoutedEventHandler? _selectionChanged;

	TextSelectionState Selection => _selection ??= new TextSelectionState(this);

	public TextPointer ContentStart => new TextPointer(this, 0, LogicalDirection.Forward);

	public TextPointer ContentEnd => new TextPointer(this, TextTree.Build(this).Length, LogicalDirection.Backward);

	/// <summary>The start of the selection, or null while nothing is selected.</summary>
	public TextPointer SelectionStart => Selection.StartPointer()!;

	/// <summary>The end of the selection, or null while nothing is selected.</summary>
	public TextPointer SelectionEnd => Selection.EndPointer()!;

	public void SelectAll() => AfterSelection(Selection.SelectAll());

	public void Select(TextPointer start, TextPointer end) => AfterSelection(Selection.Select(start, end));

	public void CopySelectionToClipboard() => Selection.CopyToClipboard();

	/// <summary>The pointer at the character nearest to <paramref name="point"/> (relative to the control).</summary>
	public TextPointer GetPositionFromPoint(global::Windows.Foundation.Point point) =>
		((global::System.Windows.Controls.TextBlock)Peer).TryGetCharacterIndex(
			new global::System.Windows.Point(point.X, point.Y), out int index)
			? new TextPointer(this, index, LogicalDirection.Forward) : null!;

	void AfterSelection(bool changed)
	{
		if (!changed)
			return;
		SetValue(SelectedTextProperty, Selection.Text());
		_selectionChanged?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
	}

	void OnContentChanged()
	{
		if (_selection != null && _selection.TextChanged)
			AfterSelection(_selection.Clear());
	}
}
