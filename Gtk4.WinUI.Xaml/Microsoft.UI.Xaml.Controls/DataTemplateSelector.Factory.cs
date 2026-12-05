namespace Microsoft.UI.Xaml.Controls;

/// <summary>A template selector is an element factory: the selected template builds the element for the data.</summary>
public partial class DataTemplateSelector : IElementFactory
{
	UIElement IElementFactory.GetElement(ElementFactoryGetArgs args) =>
		ItemElements.FromTemplate(SelectTemplate(args.Data, args.Parent), args.Data);

	void IElementFactory.RecycleElement(ElementFactoryRecycleArgs args)
	{
	}
}
