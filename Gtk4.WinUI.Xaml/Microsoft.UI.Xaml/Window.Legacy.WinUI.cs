using global::Windows.UI.Core;

namespace Microsoft.UI.Xaml;

public partial class Window
{
	/// <summary>Always null: a WinUI 3 desktop window has no <c>CoreWindow</c> (use the window's <c>AppWindow</c>).</summary>
	public CoreWindow CoreWindow => null!;

	/// <summary>Always null: a WinUI 3 window has no <c>CoreDispatcher</c> (use <see cref="DispatcherQueue"/>).</summary>
	public CoreDispatcher Dispatcher => null!;
}
