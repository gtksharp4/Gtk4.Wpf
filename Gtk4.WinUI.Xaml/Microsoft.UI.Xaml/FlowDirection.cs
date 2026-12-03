namespace Microsoft.UI.Xaml;

public enum FlowDirection
{
	LeftToRight = 0,
	RightToLeft = 1,
}

public partial class FrameworkElement
{
	public static DependencyProperty FlowDirectionProperty { get; } = DependencyProperty.Register(
		nameof(FlowDirection), typeof(FlowDirection), typeof(FrameworkElement),
		new PropertyMetadata(FlowDirection.LeftToRight));

	/// <summary>The layout and text direction; inherited by descendants through the presentation peer.</summary>
	public FlowDirection FlowDirection
	{
		get => Peer.FlowDirection == global::System.Windows.FlowDirection.RightToLeft
			? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
		set => SetValue(FlowDirectionProperty, value);
	}

	void ApplyFlowDirection(object? value) => Peer.FlowDirection = (FlowDirection)value! == FlowDirection.RightToLeft
		? global::System.Windows.FlowDirection.RightToLeft : global::System.Windows.FlowDirection.LeftToRight;
}
