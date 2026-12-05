namespace Microsoft.UI.Xaml.Controls;

/// <summary>TextReadingOrder of the NumberBox: stored; the text engine of the layer reads the flow direction only.</summary>
public partial class NumberBox
{
	public static DependencyProperty TextReadingOrderProperty { get; } = DependencyProperty.Register(
		nameof(TextReadingOrder), typeof(TextReadingOrder), typeof(NumberBox),
		new PropertyMetadata(TextReadingOrder.Default));

	public TextReadingOrder TextReadingOrder
	{
		get => (TextReadingOrder)GetValue(TextReadingOrderProperty);
		set => SetValue(TextReadingOrderProperty, value);
	}
}
