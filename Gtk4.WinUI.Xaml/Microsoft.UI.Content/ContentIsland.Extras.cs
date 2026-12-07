using Microsoft.UI.Composition;

namespace Microsoft.UI.Content;

public partial class ContentIsland
{
	bool _hitTestVisibleWhenTransparent;
	CompositionBrush? _systemBackdrop;

	/// <summary>
	/// Whether pointer input reaches the island where its content is transparent. Kept and read back: the layer hit tests
	/// the island root as a whole (see <c>IsHitTestVisible</c> of the root visual, which the site's
	/// <see cref="ProcessesPointerInput"/> sets), and does not tell transparent areas from painted ones.
	/// </summary>
	public bool IsHitTestVisibleWhenTransparent
	{
		get => _hitTestVisibleWhenTransparent;
		set => _hitTestVisibleWhenTransparent = value;
	}

	/// <summary>
	/// The brush behind the island's content. Kept and read back: the layer has no system backdrop material to draw
	/// behind a Composition island (a window's backdrop is <c>Window.SystemBackdrop</c>, a flat colour).
	/// </summary>
	public CompositionBrush SystemBackdrop
	{
		get => _systemBackdrop!;
		set => _systemBackdrop = value;
	}

	/// <summary>
	/// The UI Automation provider this island offers its site: what its <see cref="AutomationProviderRequested"/> handlers
	/// supply, the same object the site reads as <c>ChildSiteLink.AutomationProvider</c>; null when no handler supplies one.
	/// </summary>
	public object GetAutomationHostProvider() => RequestOwnAutomationProvider()!;
}
