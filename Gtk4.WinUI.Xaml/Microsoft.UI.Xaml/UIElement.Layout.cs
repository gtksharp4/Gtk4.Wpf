namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	/// <summary>WinUI rounds layout results to whole pixels by default.</summary>
	public static DependencyProperty UseLayoutRoundingProperty { get; } = DependencyProperty.Register(
		nameof(UseLayoutRounding), typeof(bool), typeof(UIElement), new PropertyMetadata(true,
			(d, e) => ((UIElement)d).Peer.UseLayoutRounding = (bool)e.NewValue));

	public bool UseLayoutRounding
	{
		get => (bool)GetValue(UseLayoutRoundingProperty);
		set => SetValue(UseLayoutRoundingProperty, value);
	}
}
