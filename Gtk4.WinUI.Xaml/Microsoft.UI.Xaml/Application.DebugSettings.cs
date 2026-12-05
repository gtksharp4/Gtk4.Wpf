namespace Microsoft.UI.Xaml;

public partial class Application
{
	/// <summary>The process-wide diagnostics of the XAML engine.</summary>
	public DebugSettings DebugSettings => DebugSettings.Instance;
}
