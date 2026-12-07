namespace Microsoft.UI.Xaml.Markup;

public partial class MarkupExtension
{
	// The real UWP MarkupExtension has only ProvideValue(): no service provider is offered.
	internal object? ProvideValueUwp() => ProvideValue();
}
