namespace Microsoft.UI.Xaml.Documents;

public sealed partial class Run
{
	public static DependencyProperty FlowDirectionProperty { get; } = DependencyProperty.Register(
		nameof(FlowDirection), typeof(FlowDirection), typeof(Run), new PropertyMetadata(FlowDirection.LeftToRight));

	/// <summary>The direction of the run, as a bidi isolate around its text.</summary>
	public FlowDirection FlowDirection
	{
		get => (FlowDirection)GetValue(FlowDirectionProperty);
		set => SetValue(FlowDirectionProperty, value);
	}
}
