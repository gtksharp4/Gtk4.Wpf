namespace Microsoft.UI.Xaml.Documents;

public sealed partial class Paragraph
{
	public static DependencyProperty TextIndentProperty { get; } = DependencyProperty.Register(
		nameof(TextIndent), typeof(double), typeof(Paragraph), new PropertyMetadata(0.0));

	/// <summary>Stored and bindable like WinUI's; the engine's text layout has no first-line indent to apply it to.</summary>
	public double TextIndent
	{
		get => (double)GetValue(TextIndentProperty);
		set => SetValue(TextIndentProperty, value);
	}
}
