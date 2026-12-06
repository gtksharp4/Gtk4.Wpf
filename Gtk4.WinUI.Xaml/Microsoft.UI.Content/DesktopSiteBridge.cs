using System;
using Microsoft.UI.Dispatching;
using global::Windows.Graphics;

namespace Microsoft.UI.Content;

/// <summary>
/// A site that shows an island in a child window of a layer window. The child window is represented by a
/// <see cref="ChildSiteLink"/> in the island of the parent window (see <c>SiteBridgeCore</c>): there is no native
/// child window, and <see cref="WindowId"/> is an id of the bridge's own. A new bridge is hidden and enabled and has no
/// area until <see cref="MoveAndResize"/>.
/// </summary>
public class DesktopSiteBridge : IClosableNotifier, IContentSiteBridge, IDisposable
{
	internal DesktopSiteBridge(SiteBridgeCore core)
	{
		Core = core;
		core.Closed += () =>
		{
			FrameworkClosed?.Invoke();
			Closed?.Invoke();
		};
	}

	internal SiteBridgeCore Core { get; }

	/// <summary>Whether bridges are supported: true, they are links of the layer's window islands.</summary>
	public static bool IsSupported() => true;

	public DispatcherQueue DispatcherQueue => Core.DispatcherQueue;

	public bool IsClosed => Core.IsClosed;

	public bool IsEnabled => Core.IsEnabled;

	public bool IsVisible => Core.IsVisible;

	public ContentLayoutDirection? LayoutDirectionOverride
	{
		get => Core.DirectionOverride;
		set => Core.SetDirectionOverride(value);
	}

	/// <summary>The scale forced on the content (0: the scale of the parent window).</summary>
	public float OverrideScale
	{
		get => Core.ScaleOverride;
		set => Core.SetScaleOverride(value);
	}

	public WindowId WindowId => new WindowId(Core.Id);

	public event ClosableNotifierHandler? Closed;

	public event ClosableNotifierHandler? FrameworkClosed;

	public void Connect(ContentIsland content) => Core.Connect(content);

	public void Disable() => Core.Disable();

	public void Enable() => Core.Enable();

	public void Hide() => Core.Hide();

	/// <summary>Places the bridge at <paramref name="rect"/>, in device pixels of the parent window's client area.</summary>
	public void MoveAndResize(RectInt32 rect) => Core.MoveAndResize(rect);

	public void MoveInZOrderAtBottom() => Core.MoveInZOrderAtBottom();

	public void MoveInZOrderAtTop() => Core.MoveInZOrderAtTop();

	public void MoveInZOrderBelow(WindowId windowId) => Core.MoveInZOrderBelow(windowId);

	public void Show() => Core.Show();

	public void Dispose() => Core.Close();
}
