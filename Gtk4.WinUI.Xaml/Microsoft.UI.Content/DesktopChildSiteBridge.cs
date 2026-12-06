using System;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;

namespace Microsoft.UI.Content;

/// <summary>A <see cref="DesktopSiteBridge"/> for a child of a window: the usual way to host an island in a window.</summary>
public sealed class DesktopChildSiteBridge : DesktopSiteBridge
{
	ContentSiteView? _view;

	DesktopChildSiteBridge(SiteBridgeCore core) : base(core)
	{
	}

	/// <summary>Creates a bridge under the window <paramref name="parentWindowId"/>, on the calling thread's queue.</summary>
	/// <exception cref="ArgumentException">The id is not that of a window of this layer.</exception>
	public static DesktopChildSiteBridge Create(Compositor compositor, WindowId parentWindowId)
	{
		if (compositor == null)
			throw new ArgumentNullException(nameof(compositor));
		return new DesktopChildSiteBridge(SiteBridgeCore.ForWindow(null, parentWindowId, true));
	}

	/// <exception cref="ArgumentException">The id is not that of a window of this layer.</exception>
	public static DesktopChildSiteBridge CreateWithDispatcherQueue(DispatcherQueue queue, WindowId parentWindowId)
	{
		if (queue == null)
			throw new ArgumentNullException(nameof(queue));
		return new DesktopChildSiteBridge(SiteBridgeCore.ForWindow(queue, parentWindowId, true));
	}

	/// <summary>
	/// With <see cref="ContentSizePolicy.ResizeContentToParentWindow"/> the bridge fills the client area of the parent
	/// and follows its size; with <see cref="ContentSizePolicy.ResizeParentWindowToContent"/> the parent window is
	/// sized to what the content requests (<c>ContentIsland.RequestSize</c>).
	/// </summary>
	public ContentSizePolicy ResizePolicy
	{
		get => Core.Policy;
		set => Core.SetPolicy(value);
	}

	/// <summary>What the hosted content sees of its site.</summary>
	public ContentSiteView SiteView => _view ??= new ContentSiteView(Core.Link);
}
