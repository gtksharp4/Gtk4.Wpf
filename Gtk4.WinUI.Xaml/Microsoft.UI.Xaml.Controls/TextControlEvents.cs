using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Arguments of TextBox.SelectionChanging: the selection about to take effect.</summary>
public sealed class TextBoxSelectionChangingEventArgs
{
	internal TextBoxSelectionChangingEventArgs(int selectionStart, int selectionLength)
	{
		SelectionStart = selectionStart;
		SelectionLength = selectionLength;
	}

	/// <summary>True to keep the selection the box had before.</summary>
	public bool Cancel { get; set; }

	public int SelectionLength { get; }

	public int SelectionStart { get; }
}

/// <summary>Arguments of RichEditBox.SelectionChanging: the selection about to take effect.</summary>
public sealed class RichEditBoxSelectionChangingEventArgs
{
	internal RichEditBoxSelectionChangingEventArgs(int selectionStart, int selectionLength)
	{
		SelectionStart = selectionStart;
		SelectionLength = selectionLength;
	}

	/// <summary>True to keep the selection the box had before.</summary>
	public bool Cancel { get; set; }

	public int SelectionLength { get; }

	public int SelectionStart { get; }
}

/// <summary>Arguments of TextCompositionStarted: the text the IME began to compose.</summary>
public sealed class TextCompositionStartedEventArgs
{
	internal TextCompositionStartedEventArgs(int startIndex, int length)
	{
		StartIndex = startIndex;
		Length = length;
	}

	public int Length { get; }

	public int StartIndex { get; }
}

/// <summary>Arguments of TextCompositionChanged: the text the IME is composing.</summary>
public sealed class TextCompositionChangedEventArgs
{
	internal TextCompositionChangedEventArgs(int startIndex, int length)
	{
		StartIndex = startIndex;
		Length = length;
	}

	public int Length { get; }

	public int StartIndex { get; }
}

/// <summary>Arguments of TextCompositionEnded: the text the IME committed.</summary>
public sealed class TextCompositionEndedEventArgs
{
	internal TextCompositionEndedEventArgs(int startIndex, int length)
	{
		StartIndex = startIndex;
		Length = length;
	}

	public int Length { get; }

	public int StartIndex { get; }
}

/// <summary>Arguments of CandidateWindowBoundsChanged: where the IME shows its candidate list.</summary>
public sealed class CandidateWindowBoundsChangedEventArgs
{
	internal CandidateWindowBoundsChangedEventArgs(Rect bounds)
	{
		Bounds = bounds;
	}

	public Rect Bounds { get; }
}

public partial class TextBox
{
	int _selectionStart;
	int _selectionLength;
	bool _revertingSelection;
	TypedEventHandler<TextBox, TextBoxSelectionChangingEventArgs>? _selectionChanging;

	/// <summary>
	/// Raised before a change of the selection takes effect; setting Cancel puts the previous selection back and
	/// SelectionChanged is not raised for it.
	/// </summary>
	public event TypedEventHandler<TextBox, TextBoxSelectionChangingEventArgs> SelectionChanging
	{
		add => _selectionChanging += value;
		remove => _selectionChanging -= value;
	}

	/// <summary>
	/// The layer's text widgets do not report the composition of an input method, so this is never raised (the text an
	/// IME commits arrives as an ordinary text change).
	/// </summary>
	public event TypedEventHandler<TextBox, TextCompositionStartedEventArgs> TextCompositionStarted
	{
		add { }
		remove { }
	}

	/// <summary>Never raised; see <see cref="TextCompositionStarted"/>.</summary>
	public event TypedEventHandler<TextBox, TextCompositionChangedEventArgs> TextCompositionChanged
	{
		add { }
		remove { }
	}

	/// <summary>Never raised; see <see cref="TextCompositionStarted"/>.</summary>
	public event TypedEventHandler<TextBox, TextCompositionEndedEventArgs> TextCompositionEnded
	{
		add { }
		remove { }
	}

	/// <summary>Never raised: GTK does not report where an input method shows its candidate window.</summary>
	public event TypedEventHandler<TextBox, CandidateWindowBoundsChangedEventArgs> CandidateWindowBoundsChanged
	{
		add { }
		remove { }
	}

	void OnPeerSelectionChanged()
	{
		if (_revertingSelection)
			return;
		var peer = (global::System.Windows.Controls.TextBox)Peer;
		int start = peer.SelectionStart, length = peer.SelectionLength;
		if (_selectionChanging != null)
		{
			var args = new TextBoxSelectionChangingEventArgs(start, length);
			_selectionChanging(this, args);
			if (args.Cancel)
			{
				_revertingSelection = true;
				try { peer.Select(global::System.Math.Min(_selectionStart, peer.Text.Length), _selectionLength); }
				finally { _revertingSelection = false; }
				return;
			}
		}
		_selectionStart = start;
		_selectionLength = length;
		_selectionChanged?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
	}
}

public partial class RichEditBox
{
	/// <summary>Raised before a change of the selection takes effect; setting Cancel keeps the previous selection.</summary>
	public event TypedEventHandler<RichEditBox, RichEditBoxSelectionChangingEventArgs> SelectionChanging
	{
		add => _selectionChanging += value;
		remove => _selectionChanging -= value;
	}

	/// <summary>Never raised: see <see cref="TextBox.TextCompositionStarted"/>.</summary>
	public event TypedEventHandler<RichEditBox, TextCompositionStartedEventArgs> TextCompositionStarted
	{
		add { }
		remove { }
	}

	/// <summary>Never raised: see <see cref="TextBox.TextCompositionStarted"/>.</summary>
	public event TypedEventHandler<RichEditBox, TextCompositionChangedEventArgs> TextCompositionChanged
	{
		add { }
		remove { }
	}

	/// <summary>Never raised: see <see cref="TextBox.TextCompositionStarted"/>.</summary>
	public event TypedEventHandler<RichEditBox, TextCompositionEndedEventArgs> TextCompositionEnded
	{
		add { }
		remove { }
	}

	/// <summary>Never raised: see <see cref="TextBox.CandidateWindowBoundsChanged"/>.</summary>
	public event TypedEventHandler<RichEditBox, CandidateWindowBoundsChangedEventArgs> CandidateWindowBoundsChanged
	{
		add { }
		remove { }
	}

	TypedEventHandler<RichEditBox, RichEditBoxSelectionChangingEventArgs>? _selectionChanging;

	void HookSelectionChanging() => _box.SelectionChanging += (s, e) =>
	{
		if (_selectionChanging == null)
			return;
		var args = new RichEditBoxSelectionChangingEventArgs(e.SelectionStart, e.SelectionLength);
		_selectionChanging(this, args);
		e.Cancel = args.Cancel;
	};
}
