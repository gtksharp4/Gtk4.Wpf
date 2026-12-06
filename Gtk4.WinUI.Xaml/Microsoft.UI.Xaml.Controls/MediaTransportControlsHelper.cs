namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The DropoutOrder attached property: the order in which an element of a custom MediaTransportControls template
/// is dropped when there is no room. It is stored; the layer's controls do not drop elements.
/// </summary>
public sealed class MediaTransportControlsHelper
{
	MediaTransportControlsHelper()
	{
	}

	public static DependencyProperty DropoutOrderProperty { get; } = DependencyProperty.RegisterAttached(
		"DropoutOrder", typeof(int?), typeof(MediaTransportControlsHelper), new PropertyMetadata(null!));

	public static int? GetDropoutOrder(UIElement element)
	{
		if (element == null)
			throw new global::System.ArgumentNullException(nameof(element));
		return (int?)element.GetValue(DropoutOrderProperty);
	}

	public static void SetDropoutOrder(UIElement element, int? value)
	{
		if (element == null)
			throw new global::System.ArgumentNullException(nameof(element));
		element.SetValue(DropoutOrderProperty, value!);
	}
}
