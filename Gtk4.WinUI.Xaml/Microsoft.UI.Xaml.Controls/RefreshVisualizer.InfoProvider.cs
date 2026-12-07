namespace Microsoft.UI.Xaml.Controls;

public partial class RefreshVisualizer
{
	/// <summary>
	/// The identifier of the property that holds the info provider the visualizer follows (the pull gesture of a scroller).
	/// The provider type is internal in WinUI, and the layer has no pull gesture, so nothing sets it; the identifier
	/// exists for code that names it.
	/// </summary>
	public static DependencyProperty InfoProviderProperty { get; } = DependencyProperty.Register(
		"InfoProvider", typeof(object), typeof(RefreshVisualizer), new PropertyMetadata(null!));
}
