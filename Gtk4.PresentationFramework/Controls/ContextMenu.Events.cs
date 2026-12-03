namespace System.Windows.Controls;

public partial class ContextMenu
{
	FrameworkElement? _target;
	bool _placementTargetSet;
	bool _openedWithoutPopup;

	/// <summary>Bubble event raised when the menu opened.</summary>
	public static readonly RoutedEvent OpenedEvent = EventManager.RegisterRoutedEvent(
		"Opened", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ContextMenu));

	/// <summary>Bubble event raised when the menu closed.</summary>
	public static readonly RoutedEvent ClosedEvent = EventManager.RegisterRoutedEvent(
		"Closed", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ContextMenu));

	/// <summary>Occurs when the menu opened.</summary>
	public event RoutedEventHandler Opened
	{
		add => AddHandler(OpenedEvent, value);
		remove => RemoveHandler(OpenedEvent, value);
	}

	/// <summary>Occurs when the menu closed.</summary>
	public event RoutedEventHandler Closed
	{
		add => AddHandler(ClosedEvent, value);
		remove => RemoveHandler(ClosedEvent, value);
	}

	/// <summary>Opens the menu on <paramref name="target"/> (the element that owns the context menu).</summary>
	internal void OpenFor(FrameworkElement target) => OpenFor(target, null, default);

	/// <summary>Opens the menu on <paramref name="target"/> at the mouse point <paramref name="position"/>, given in
	/// the coordinates of <paramref name="source"/>'s anchor widget (the element that was right-clicked).</summary>
	internal void OpenFor(FrameworkElement target, UIElement? source, Point position)
	{
		_target = target;
		// As in WPF the owner becomes the placement target only when none is set, and only while the menu is open.
		if (PlacementTarget == null)
		{
			PlacementTarget = target;
			_placementTargetSet = true;
		}
		// A popover needs a rooted parent; without a window only the open state is recorded.
		var anchor = target.PopupAnchorWidget;
		if (anchor.Root != null)
			Open(anchor, PointIn(anchor, source, position));
		else
			MarkOpenWithoutPopup();
		RaiseEvent(new RoutedEventArgs(OpenedEvent));
	}

	static Point? PointIn(Gtk.Widget anchor, UIElement? source, Point position)
	{
		if (source == null) return null;
		var from = source is FrameworkElement fe ? fe.PopupAnchorWidget : source.Widget;
		if (from.Handle == anchor.Handle) return position;
		return from.TranslateCoordinates(anchor, position.X, position.Y, out double x, out double y)
			? new Point(x, y)
			: null;
	}

	void MarkOpenWithoutPopup()
	{
		_openedWithoutPopup = true;
		_updating = true;
		try { SetValue(IsOpenProperty, true); }
		finally { _updating = false; }
	}

	void OnClosedCore()
	{
		RaiseEvent(new RoutedEventArgs(ClosedEvent));
		if (_placementTargetSet)
		{
			_placementTargetSet = false;
			ClearValue(PlacementTargetProperty);
		}
		var target = _target;
		_target = null;
		target?.RaiseEvent(new ContextMenuEventArgs(target, opening: false));
	}
}
