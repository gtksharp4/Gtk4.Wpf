using System.Windows.Media;

namespace System.Windows;

public partial class Window
{
	/// <summary>Identifies the <see cref="DpiChanged"/> routed event (Bubble).</summary>
	public static readonly RoutedEvent DpiChangedEvent = EventManager.RegisterRoutedEvent(
		"DpiChanged", RoutingStrategy.Bubble, typeof(DpiChangedEventHandler), typeof(Window));

	DpiScale _lastDpi = new DpiScale(1, 1);

	/// <summary>Occurs when the DPI the window is rendered at changes (GTK's scale factor).</summary>
	public event DpiChangedEventHandler DpiChanged
	{
		add => AddHandler(DpiChangedEvent, value);
		remove => RemoveHandler(DpiChangedEvent, value);
	}

	/// <summary>Raises <see cref="DpiChanged"/>.</summary>
	protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi) =>
		RaiseEvent(new DpiChangedEventArgs(oldDpi, newDpi, DpiChangedEvent, this));

	void WireDpiNotifications(Gtk.Window win)
	{
		_lastDpi = VisualTreeHelper.GetDpi(this);
		win.AddNotification("scale-factor", (_, _) => SyncDpi());
	}

	// notify::scale-factor: re-reads the scale and, when it changed, walks the tree as WPF's root visual does.
	void SyncDpi()
	{
		var newDpi = VisualTreeHelper.GetDpi(this);
		if (newDpi.DpiScaleX == _lastDpi.DpiScaleX && newDpi.DpiScaleY == _lastDpi.DpiScaleY) return;
		var oldDpi = _lastDpi;
		_lastDpi = newDpi;
		NotifyDpiChanged(oldDpi, newDpi);
	}

	/// <summary>Runs <c>OnDpiChanged</c> on this window and every visual below it; also the test seam.</summary>
	internal void NotifyDpiChanged(DpiScale oldDpi, DpiScale newDpi) => RaiseDpiChangedTree(this, oldDpi, newDpi);

	static void RaiseDpiChangedTree(DependencyObject node, DpiScale oldDpi, DpiScale newDpi)
	{
		if (node is Visual visual)
			visual.RaiseDpiChanged(oldDpi, newDpi);
		for (int i = 0, n = VisualTreeHelper.GetChildrenCount(node); i < n; i++)
			RaiseDpiChangedTree(VisualTreeHelper.GetChild(node, i), oldDpi, newDpi);
	}
}
