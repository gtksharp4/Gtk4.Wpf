namespace System.Windows.Controls;

public partial class TextBox
{
	bool _caretHidden;

	/// <summary>Hides the text caret of a multi-line box (consumed by the WinUI layer's CaretType.Null).</summary>
	internal bool CaretHidden
	{
		get => _caretHidden;
		set
		{
			_caretHidden = value;
			ApplyCaretVisibility();
		}
	}

	void ApplyCaretVisibility()
	{
		if (_textView != null)
			_textView.CursorVisible = !_caretHidden;
	}
}
