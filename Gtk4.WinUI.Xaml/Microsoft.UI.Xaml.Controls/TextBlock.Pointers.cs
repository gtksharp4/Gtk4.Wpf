using System;
using Microsoft.UI.Xaml.Documents;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The text positions and the selection of the TextBlock. The selection is a model only: it is not drawn and the
/// pointer cannot change it (see <see cref="Microsoft.UI.Xaml.Documents.TextPointer"/> for the offsets).
/// </summary>
public sealed partial class TextBlock
{
	TextSelectionState? _selection;
	RoutedEventHandler? _selectionChanged;

	public static DependencyProperty SelectedTextProperty { get; } = DependencyProperty.Register(
		nameof(SelectedText), typeof(string), typeof(TextBlock), new PropertyMetadata(string.Empty));

	TextSelectionState Selection => _selection ??= new TextSelectionState(this);

	public TextPointer ContentStart => new TextPointer(this, 0, LogicalDirection.Forward);

	public TextPointer ContentEnd => new TextPointer(this, TextTree.Build(this).Length, LogicalDirection.Backward);

	/// <summary>The start of the selection, or null while nothing is selected.</summary>
	public TextPointer SelectionStart => Selection.StartPointer()!;

	/// <summary>The end of the selection, or null while nothing is selected.</summary>
	public TextPointer SelectionEnd => Selection.EndPointer()!;

	public string SelectedText => (string)GetValue(SelectedTextProperty);

	public event RoutedEventHandler SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	public void SelectAll() => AfterSelection(Selection.SelectAll());

	public void Select(TextPointer start, TextPointer end) => AfterSelection(Selection.Select(start, end));

	public void CopySelectionToClipboard() => Selection.CopyToClipboard();

	void AfterSelection(bool changed)
	{
		if (!changed)
			return;
		SetValue(SelectedTextProperty, Selection.Text());
		_selectionChanged?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
	}

	/// <summary>The inlines changed: a selection of the old text is dropped.</summary>
	void OnContentChanged()
	{
		if (_selection != null && _selection.TextChanged)
			AfterSelection(_selection.Clear());
	}
}
