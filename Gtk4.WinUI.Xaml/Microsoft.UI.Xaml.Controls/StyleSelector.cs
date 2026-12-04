namespace Microsoft.UI.Xaml.Controls;

/// <summary>Chooses a <see cref="Style"/> per item. Override <c>SelectStyleCore</c>.</summary>
public class StyleSelector
{
	public StyleSelector()
	{
	}

	public Style SelectStyle(object item, DependencyObject container) => SelectStyleCore(item, container);

	protected virtual Style SelectStyleCore(object item, DependencyObject container) => null!;
}
