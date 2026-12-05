namespace Microsoft.UI.Xaml;

public partial class Window
{
	/// <summary>The compositor of the window (shared by the windows of the process).</summary>
	public global::Microsoft.UI.Composition.Compositor Compositor => Hosting.CompositorSource.Shared;
}
