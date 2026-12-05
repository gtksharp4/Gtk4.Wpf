namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	public static DependencyProperty AllowDropProperty { get; } = DependencyProperty.Register(
		nameof(AllowDrop), typeof(bool), typeof(UIElement), new PropertyMetadata(false,
			(d, e) => ((UIElement)d).Peer.AllowDrop = (bool)e.NewValue));

	/// <summary>Whether the element is a drop target; mirrored to the peer's drop target registration.</summary>
	public bool AllowDrop
	{
		get => (bool)GetValue(AllowDropProperty);
		set => SetValue(AllowDropProperty, value);
	}
}
