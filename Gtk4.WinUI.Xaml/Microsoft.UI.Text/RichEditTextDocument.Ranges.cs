using System;

namespace Microsoft.UI.Text;

public sealed partial class RichEditTextDocument
{
	TextSelection? _selection;
	Func<(int Start, int Length)>? _readSelection;
	Action<int, int>? _writeSelection;
	RichEditMathMode _mathMode;
	int _fallbackStart;
	int _fallbackLength;
	Story? _story;

	Story StoryOf => _story ??= new Story(this);

	sealed class Story : ITextStory
	{
		readonly RichEditTextDocument _owner;

		public Story(RichEditTextDocument owner)
		{
			_owner = owner;
		}

		public TextFormatStore Formats => _owner.Formats;

		public ITextHost? Host => _owner._host;

		public (int Start, int End) SelectionBounds
		{
			get
			{
				var selection = _owner.Selection;
				return (selection.StartPosition, selection.EndPosition);
			}
		}

		public string Text
		{
			get => (_owner._get() ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
			set => _owner._set(value);
		}
	}

	/// <summary>Ties the selection to the selection of the box that owns the document.</summary>
	internal void AttachSelection(Func<(int Start, int Length)> read, Action<int, int> write)
	{
		_readSelection = read;
		_writeSelection = write;
		_selection = null;
	}

	/// <summary>
	/// A range of the plain text (see <see cref="ITextRange"/> for what it supports); positions past the text are
	/// moved to its end, and an end before the start moves the start with it.
	/// </summary>
	public ITextRange GetRange(int startPosition, int endPosition) =>
		new RichEditTextRange(new TextRange(StoryOf, startPosition, endPosition));

	/// <summary>The selection of the box (see <see cref="ITextSelection"/>).</summary>
	public ITextSelection Selection => _selection ??= new TextSelection(
		StoryOf,
		_readSelection ?? (() => (_fallbackStart, _fallbackLength)),
		_writeSelection ?? ((start, length) => { _fallbackStart = start; _fallbackLength = length; }));

	/// <summary>Stored only: the box does not render math.</summary>
	public void SetMathMode(RichEditMathMode mode) => _mathMode = mode;

	public RichEditMathMode GetMathMode() => _mathMode;
}
