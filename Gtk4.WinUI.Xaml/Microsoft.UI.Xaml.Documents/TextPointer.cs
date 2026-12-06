using System;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// A position in the text of a <c>TextBlock</c> or <c>RichTextBlock</c>. Deviation from WinUI: <see cref="Offset"/>
/// counts characters (see <c>TextTree</c>), not the symbols of the text tree, so the start of a run and the start of its
/// content have the same offset, and the offsets agree with the indexes of <see cref="TextRange"/>. A pointer reflects
/// the text it was made from: after the text changes, an offset past the end gives no character rectangle.
/// </summary>
public sealed class TextPointer
{
	readonly FrameworkElement _host;
	readonly int _offset;
	readonly LogicalDirection _direction;

	internal TextPointer(FrameworkElement host, int offset, LogicalDirection direction)
	{
		_host = host;
		_offset = offset;
		_direction = direction;
	}

	/// <summary>The character offset from the start of the text.</summary>
	public int Offset => _offset;

	/// <summary>The side of the position the pointer sticks to.</summary>
	public LogicalDirection LogicalDirection => _direction;

	/// <summary>The innermost text element holding the position, or the text control itself.</summary>
	public DependencyObject Parent => TextTree.Build(_host).ParentAt(_host, _offset, _direction);

	/// <summary>The text control the pointer belongs to.</summary>
	public FrameworkElement VisualParent => _host;

	/// <summary>
	/// The rectangle of the character on the <paramref name="direction"/> side of the position, relative to the text
	/// control: the character at <see cref="Offset"/> going forward, the one before it going backward. The rectangle
	/// is empty (width zero) at the ends of the text, and all zero until the control has been laid out.
	/// </summary>
	public Rect GetCharacterRect(LogicalDirection direction)
	{
		int index = direction == LogicalDirection.Forward ? _offset : _offset - 1;
		var peer = (WpfC.TextBlock)_host.Peer;
		// Before the first character going backward: the empty rectangle at the start.
		bool atStart = index < 0;
		if (!peer.TryGetCharacterRect(atStart ? 0 : index, out var rect))
			return new Rect(0, 0, 0, 0);
		return new Rect(rect.X, rect.Y, atStart ? 0 : rect.Width, rect.Height);
	}

	/// <summary>The pointer <paramref name="offset"/> characters away, or null when that is outside the text.</summary>
	public TextPointer GetPositionAtOffset(int offset, LogicalDirection direction)
	{
		long target = (long)_offset + offset;
		if (target < 0 || target > TextTree.Build(_host).Length)
			return null!;
		return new TextPointer(_host, (int)target, direction);
	}
}
