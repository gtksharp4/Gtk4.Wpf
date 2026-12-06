using Microsoft.UI.Xaml.Automation.Text;

namespace Microsoft.UI.Xaml.Automation.Provider;

/// <summary>Exposes the text of a control as ranges (a text box, a document).</summary>
public interface ITextProvider
{
	ITextRangeProvider DocumentRange { get; }

	SupportedTextSelection SupportedTextSelection { get; }

	ITextRangeProvider[] GetSelection();

	ITextRangeProvider[] GetVisibleRanges();

	ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement);

	ITextRangeProvider RangeFromPoint(global::Windows.Foundation.Point screenLocation);
}

/// <summary>A text provider that also reports the caret and the range of an annotation.</summary>
public interface ITextProvider2 : ITextProvider
{
	ITextRangeProvider RangeFromAnnotation(IRawElementProviderSimple annotationElement);

	ITextRangeProvider GetCaretRange(out bool isActive);
}

/// <summary>A text provider whose text a client can edit and whose composition it can read.</summary>
public interface ITextEditProvider : ITextProvider
{
	ITextRangeProvider GetActiveComposition();

	ITextRangeProvider GetConversionTarget();
}

/// <summary>Exposes an element that is a child of a text container (an inline object).</summary>
public interface ITextChildProvider
{
	IRawElementProviderSimple TextContainer { get; }

	ITextRangeProvider TextRange { get; }
}

/// <summary>A contiguous span of the text of an <see cref="ITextProvider"/>.</summary>
public interface ITextRangeProvider
{
	ITextRangeProvider Clone();

	bool Compare(ITextRangeProvider textRangeProvider);

	int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider textRangeProvider,
		TextPatternRangeEndpoint targetEndpoint);

	void ExpandToEnclosingUnit(TextUnit unit);

	ITextRangeProvider FindAttribute(int attributeId, object value, bool backward);

	ITextRangeProvider FindText(string text, bool backward, bool ignoreCase);

	object GetAttributeValue(int attributeId);

	void GetBoundingRectangles(out double[] returnValue);

	IRawElementProviderSimple GetEnclosingElement();

	string GetText(int maxLength);

	int Move(TextUnit unit, int count);

	int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count);

	void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider textRangeProvider,
		TextPatternRangeEndpoint targetEndpoint);

	void Select();

	void AddToSelection();

	void RemoveFromSelection();

	void ScrollIntoView(bool alignToTop);

	IRawElementProviderSimple[] GetChildren();
}

/// <summary>A text range that can show the context menu of its text.</summary>
public interface ITextRangeProvider2 : ITextRangeProvider
{
	void ShowContextMenu();
}
