namespace Microsoft.UI.Xaml.Controls;

public partial class ContentPresenter
{
	public static DependencyProperty TextWrappingProperty { get; } = DependencyProperty.Register(
		nameof(TextWrapping), typeof(TextWrapping), typeof(ContentPresenter), new PropertyMetadata(TextWrapping.NoWrap));

	/// <summary>Stored and bindable like WinUI's; text content is shown by the engine's own presenter, which does not wrap.</summary>
	public TextWrapping TextWrapping
	{
		get => (TextWrapping)GetValue(TextWrappingProperty);
		set => SetValue(TextWrappingProperty, value);
	}
}
