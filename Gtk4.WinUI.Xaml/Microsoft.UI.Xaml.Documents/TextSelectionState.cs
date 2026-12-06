using System;
using Windows.ApplicationModel.DataTransfer;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// The selection of a <c>TextBlock</c> or <c>RichTextBlock</c>. It is a model only: <c>Select</c> and <c>SelectAll</c>
/// set the range that <c>SelectedText</c>, <c>SelectionStart</c>, <c>SelectionEnd</c> and
/// <c>CopySelectionToClipboard</c> report, but the engine draws no selection highlight and the user cannot select
/// the text with the pointer.
/// </summary>
sealed class TextSelectionState
{
	readonly FrameworkElement _host;
	int _start = -1;
	int _end = -1;
	string _snapshot = string.Empty;

	public TextSelectionState(FrameworkElement host)
	{
		_host = host;
	}

	public bool HasSelection => _start >= 0;

	/// <summary>Selects between two pointers of the host (in either order). True when the selection changed.</summary>
	public bool Select(TextPointer start, TextPointer end)
	{
		if (start == null) throw new ArgumentNullException(nameof(start));
		if (end == null) throw new ArgumentNullException(nameof(end));
		if (!ReferenceEquals(start.VisualParent, _host) || !ReferenceEquals(end.VisualParent, _host))
			throw new ArgumentException("The pointers belong to another text control.");
		int a = Math.Min(start.Offset, end.Offset);
		int b = Math.Max(start.Offset, end.Offset);
		return Set(a, b);
	}

	public bool SelectAll() => Set(0, TextTree.Build(_host).Length);

	/// <summary>Whether the text is no longer the text that was selected.</summary>
	public bool TextChanged => HasSelection && TextTree.Build(_host).Text != _snapshot;

	/// <summary>Drops the selection (the text changed).</summary>
	public bool Clear() => Set(-1, -1);

	bool Set(int start, int end)
	{
		if (start == end)
			start = end = -1;
		if (_start == start && _end == end)
			return false;
		_snapshot = start < 0 ? string.Empty : TextTree.Build(_host).Text;
		_start = start;
		_end = end;
		return true;
	}

	public string Text()
	{
		if (!HasSelection)
			return string.Empty;
		string text = TextTree.Build(_host).Text;
		int start = Math.Min(_start, text.Length);
		int end = Math.Min(_end, text.Length);
		return text.Substring(start, end - start);
	}

	public TextPointer? StartPointer() =>
		HasSelection ? new TextPointer(_host, _start, LogicalDirection.Forward) : null;

	public TextPointer? EndPointer() =>
		HasSelection ? new TextPointer(_host, _end, LogicalDirection.Backward) : null;

	public void CopyToClipboard()
	{
		string text = Text();
		if (text.Length == 0)
			return;
		var package = new DataPackage();
		package.SetText(text);
		Clipboard.SetContent(package);
	}
}
