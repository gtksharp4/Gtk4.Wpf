namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// The base class of the highlighter types of the real projection: it has no public members and no public constructor.
/// <see cref="TextHighlighter"/> is not derived from it (it derives from Object in the projection too).
/// </summary>
public class TextHighlighterBase : DependencyObject
{
	internal TextHighlighterBase()
	{
	}
}
