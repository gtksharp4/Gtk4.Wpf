namespace Microsoft.UI.Xaml.Controls;

public partial class RefreshVisualizer
{
	/// <summary>
	/// The identifier of the property a refresh container sets to connect its info provider. The layer's refresh
	/// container drives the visualizer directly, so nothing sets it and it has no accessor, as in WinUI.
	/// </summary>
	public static DependencyProperty InfoProviderProperty { get; } = DependencyProperty.Register(
		"InfoProvider", typeof(object), typeof(RefreshVisualizer), new PropertyMetadata(null!));
}
