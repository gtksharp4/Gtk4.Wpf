namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// The text positions of a text element. They are null while the element is not in a <c>TextBlock</c> or
/// <c>RichTextBlock</c>. The engine does not count the element tags of the text tree, so the element start and the
/// content start have the same offset, as do the content end and the element end.
/// </summary>
public partial class TextElement
{
	public TextPointer ContentStart => PointerAt(start: true);

	public TextPointer ContentEnd => PointerAt(start: false);

	public TextPointer ElementStart => PointerAt(start: true);

	public TextPointer ElementEnd => PointerAt(start: false);

	TextPointer PointerAt(bool start)
	{
		var host = TextTree.HostOf(this);
		if (host == null || !TextTree.Build(host).TryGetRange(this, out int from, out int to))
			return null!;
		return start ? new TextPointer(host, from, LogicalDirection.Forward)
			: new TextPointer(host, to, LogicalDirection.Backward);
	}
}
