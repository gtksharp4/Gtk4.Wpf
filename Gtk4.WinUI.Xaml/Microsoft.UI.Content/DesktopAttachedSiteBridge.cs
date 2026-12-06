using System;
using Microsoft.UI.Dispatching;

namespace Microsoft.UI.Content;

/// <summary>
/// A site that attaches an island to an existing window as that window's content: the content fills the client area
/// and follows its size. The bridge is shown and enabled at once and has the id of the window it is attached to.
/// </summary>
public sealed class DesktopAttachedSiteBridge : IClosableNotifier, IContentSiteBridge, IContentSiteInput, IDisposable
{
	readonly SiteBridgeCore _core;

	internal SiteBridgeCore Core => _core;
	readonly WindowId _windowId;
	ContentSiteView? _view;

	DesktopAttachedSiteBridge(SiteBridgeCore core, WindowId windowId)
	{
		_core = core;
		_windowId = windowId;
		core.SetPolicy(ContentSizePolicy.ResizeContentToParentWindow);
		core.Show();
		core.Closed += () =>
		{
			FrameworkClosed?.Invoke();
			Closed?.Invoke();
		};
	}

	/// <exception cref="ArgumentException">The id is not that of a window of this layer.</exception>
	public static DesktopAttachedSiteBridge CreateFromWindowId(DispatcherQueue queue, WindowId windowId)
	{
		if (queue == null)
			throw new ArgumentNullException(nameof(queue));
		return new DesktopAttachedSiteBridge(SiteBridgeCore.ForWindow(queue, windowId, true), windowId);
	}

	public DispatcherQueue DispatcherQueue => _core.DispatcherQueue;

	public bool IsClosed => _core.IsClosed;

	public ContentLayoutDirection? LayoutDirectionOverride
	{
		get => _core.DirectionOverride;
		set => _core.SetDirectionOverride(value);
	}

	public float OverrideScale
	{
		get => _core.ScaleOverride;
		set => _core.SetScaleOverride(value);
	}

	public bool ProcessesKeyboardInput
	{
		get => _core.Link.ProcessesKeyboardInput;
		set => _core.Link.ProcessesKeyboardInput = value;
	}

	public bool ProcessesPointerInput
	{
		get => _core.Link.ProcessesPointerInput;
		set => _core.Link.ProcessesPointerInput = value;
	}

	public ContentSiteView SiteView => _view ??= new ContentSiteView(_core.Link);

	public WindowId WindowId => _windowId;

	public event ClosableNotifierHandler? Closed;

	public event ClosableNotifierHandler? FrameworkClosed;

	public void Connect(ContentIsland content) => _core.Connect(content);

	public void Dispose() => _core.Close();
}
