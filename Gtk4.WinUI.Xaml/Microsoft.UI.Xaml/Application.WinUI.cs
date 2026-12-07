namespace Microsoft.UI.Xaml;

public partial class Application
{
	/// <summary>WinUI: the application exits when its last window closes, unless the shutdown mode says otherwise.</summary>
	bool ShouldExitOnLastWindowClose() => DispatcherShutdownMode == DispatcherShutdownMode.OnLastWindowClose;
}
