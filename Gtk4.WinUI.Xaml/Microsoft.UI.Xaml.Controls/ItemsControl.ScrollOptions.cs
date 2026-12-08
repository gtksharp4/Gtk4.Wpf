using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The <see cref="ScrollViewer"/> attached options set on an items control that scrolls its own items (ListBox,
/// ListView, GridView): in WinUI the list's template binds them to its ScrollViewer. The scroll bar visibilities, the
/// scroll modes, <c>IsScrollInertiaEnabled</c> and the two scroll chaining flags act on the list's own viewer; a value
/// that was never set keeps the list's default (Disabled and Auto for ListView and GridView, Auto and Auto for ListBox).
/// </summary>
public partial class ItemsControl
{
	WpfC.ScrollBarVisibility _hostHorizontalDefault;
	WpfC.ScrollBarVisibility _hostVerticalDefault;
	bool _hostDefaultsRead;
	bool _hostHorizontalSet;
	bool _hostVerticalSet;
	bool _hostChainingAttached;

	/// <summary>Whether the control scrolls through its own viewer, which the attached scrolling options configure.</summary>
	internal bool HostsOwnScrollViewer => Peer is WpfC.ScrollViewer;

	/// <summary>Applies the attached <see cref="ScrollViewer"/> option <paramref name="dp"/> just changed on this control.</summary>
	internal void ApplyHostedScrollOption(DependencyProperty dp)
	{
		if (Peer is not WpfC.ScrollViewer scroller)
			return;
		if (!_hostDefaultsRead)
		{
			_hostDefaultsRead = true;
			_hostHorizontalDefault = scroller.HorizontalScrollBarVisibility;
			_hostVerticalDefault = scroller.VerticalScrollBarVisibility;
		}
		if (dp == ScrollViewer.HorizontalScrollBarVisibilityProperty)
			_hostHorizontalSet = true;
		else if (dp == ScrollViewer.VerticalScrollBarVisibilityProperty)
			_hostVerticalSet = true;
		if (dp == ScrollViewer.HorizontalScrollBarVisibilityProperty || dp == ScrollViewer.HorizontalScrollModeProperty)
			scroller.HorizontalScrollBarVisibility = ScrollViewer.Effective(
				_hostHorizontalSet ? ScrollViewer.GetHorizontalScrollBarVisibility(this) : (ScrollBarVisibility)(int)_hostHorizontalDefault,
				ScrollViewer.GetHorizontalScrollMode(this));
		else if (dp == ScrollViewer.VerticalScrollBarVisibilityProperty || dp == ScrollViewer.VerticalScrollModeProperty)
			scroller.VerticalScrollBarVisibility = ScrollViewer.Effective(
				_hostVerticalSet ? ScrollViewer.GetVerticalScrollBarVisibility(this) : (ScrollBarVisibility)(int)_hostVerticalDefault,
				ScrollViewer.GetVerticalScrollMode(this));
		else if (dp == ScrollViewer.IsScrollInertiaEnabledProperty)
		{
			if (scroller.Widget is Gtk.ScrolledWindow window)
				window.KineticScrolling = ScrollViewer.GetIsScrollInertiaEnabled(this);
		}
		else if (dp == ScrollViewer.IsHorizontalScrollChainingEnabledProperty
			|| dp == ScrollViewer.IsVerticalScrollChainingEnabledProperty)
			AttachHostedChaining(scroller);
	}

	void AttachHostedChaining(WpfC.ScrollViewer scroller)
	{
		if (_hostChainingAttached || scroller.Widget is not Gtk.ScrolledWindow window)
			return;
		_hostChainingAttached = true;
		var controller = new Gtk.EventControllerScroll(
			Gtk.EventControllerScrollFlags.Vertical | Gtk.EventControllerScrollFlags.Horizontal);
		controller.Scroll += (o, args) => args.RetVal = SwallowsChainedScroll(args.Dx, args.Dy);
		window.AddController(controller);
	}

	/// <summary>
	/// Whether a scroll the list's viewer could not use must stop here instead of moving the parent viewer: the axis
	/// scrolls but its chaining is turned off.
	/// </summary>
	internal bool SwallowsChainedScroll(double dx, double dy) =>
		Peer is WpfC.ScrollViewer scroller
		&& (dy != 0 && scroller.VerticalScrollBarVisibility != WpfC.ScrollBarVisibility.Disabled
			&& !ScrollViewer.GetIsVerticalScrollChainingEnabled(this)
			|| dx != 0 && scroller.HorizontalScrollBarVisibility != WpfC.ScrollBarVisibility.Disabled
			&& !ScrollViewer.GetIsHorizontalScrollChainingEnabled(this));
}
