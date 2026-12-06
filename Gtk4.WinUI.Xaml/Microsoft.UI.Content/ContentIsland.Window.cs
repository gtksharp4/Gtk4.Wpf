using System.Numerics;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace Microsoft.UI.Content;

public partial class ContentIsland
{
	readonly Window? _window;
	global::System.Action? _unhook;

	/// <summary>The island of a window: it follows the window size, visibility, scale, direction and display.</summary>
	internal static ContentIsland ForWindow(Window window)
	{
		var island = new ContentIsland(window.Compositor.CreateContainerVisual(), window);
		island.HookWindow();
		island.Refresh();
		if (window.IsClosedWindow)
			island.Dispose();
		return island;
	}

	void HookWindow()
	{
		var window = _window!;
		var peer = window.Peer;
		global::System.Windows.SizeChangedEventHandler size = (s, e) => Refresh(false);
		global::System.Windows.DependencyPropertyChangedEventHandler visible = (s, e) => Refresh(false);
		global::System.Windows.DpiChangedEventHandler dpi = (s, e) => Refresh();
		global::System.EventHandler layout = (s, e) => Refresh(false);
		global::Windows.Foundation.TypedEventHandler<AppWindow, AppWindowChangedEventArgs> changed = (s, e) => Refresh();
		// Peer.Closed fires once the window is gone; Window.Closed can be cancelled with Handled.
		global::System.EventHandler closed = (s, e) => Dispose();
		peer.SizeChanged += size;
		peer.IsVisibleChanged += visible;
		peer.DpiChanged += dpi;
		peer.LayoutUpdated += layout;
		window.AppWindow.Changed += changed;
		peer.Closed += closed;
		_unhook = () =>
		{
			peer.SizeChanged -= size;
			peer.IsVisibleChanged -= visible;
			peer.DpiChanged -= dpi;
			peer.LayoutUpdated -= layout;
			window.AppWindow.Changed -= changed;
			peer.Closed -= closed;
		};
	}

	void CloseWindowBinding()
	{
		_unhook?.Invoke();
		_unhook = null;
	}

	IslandState ComputeWindow()
	{
		var window = _window!;
		var peer = window.Peer;
		var size = new Vector2((float)global::System.Math.Max(0.0, peer.ActualWidth), (float)global::System.Math.Max(0.0, peer.ActualHeight));
		// The direction is the site's (the window surface), never the content's.
		var direction = peer.FlowDirection == global::System.Windows.FlowDirection.RightToLeft
			? ContentLayoutDirection.RightToLeft : ContentLayoutDirection.LeftToRight;
		return new IslandState(
			size, direction, window.DisplayScale, true, window.Visible, Matrix4x4.Identity, Matrix4x4.Identity);
	}

	void UpdateWindowEnvironment()
	{
		var window = _window!;
		var id = window.AppWindow.Id;
		var area = DisplayArea.GetFromWindowId(id, DisplayAreaFallback.Nearest);
		_environment.Update(id, area?.DisplayId ?? default, window.DisplayScale);
	}
}
