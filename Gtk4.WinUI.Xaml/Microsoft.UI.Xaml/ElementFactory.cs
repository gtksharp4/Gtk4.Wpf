namespace Microsoft.UI.Xaml;

/// <summary>Builds and recycles the elements of an ItemsRepeater.</summary>
public interface IElementFactory
{
	UIElement GetElement(ElementFactoryGetArgs args);

	void RecycleElement(ElementFactoryRecycleArgs args);
}

public class ElementFactoryGetArgs
{
	public ElementFactoryGetArgs()
	{
	}

	public object Data { get; set; } = null!;

	public UIElement Parent { get; set; } = null!;
}

public class ElementFactoryRecycleArgs
{
	public ElementFactoryRecycleArgs()
	{
	}

	public UIElement Element { get; set; } = null!;

	public UIElement Parent { get; set; } = null!;
}

/// <summary>
/// A DataTemplate is an element factory: it builds the template content for the data and makes the data the
/// element's DataContext. Recycling drops the element (there is no recycle pool).
/// </summary>
public partial class DataTemplate : IElementFactory
{
	UIElement IElementFactory.GetElement(ElementFactoryGetArgs args) =>
		ItemElements.FromTemplate(this, args.Data);

	void IElementFactory.RecycleElement(ElementFactoryRecycleArgs args)
	{
	}
}

static class ItemElements
{
	/// <summary>The template content for <paramref name="data"/>, with the data as its DataContext.</summary>
	public static UIElement FromTemplate(DataTemplate? template, object? data)
	{
		var element = template?.Instantiate(null);
		if (element == null)
		{
			var text = new Controls.TextBlock { Text = data?.ToString() ?? string.Empty };
			text.DataContext = data!;
			return text;
		}
		element.DataContext = data!;
		return element;
	}
}
