namespace Microsoft.UI.Xaml;

public partial class Window
{
	/// <summary>Test seam: windows created from now on show without taking focus (see the UI test driver).</summary>
	internal static bool DefaultNoActivate { get; set; }

	bool _noActivate = DefaultNoActivate;
}
