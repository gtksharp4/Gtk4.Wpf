using System;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Gives a <c>Control</c> that overrides <c>MeasureOverride</c> or <c>ArrangeOverride</c> the WinUI layout contract:
/// the widget of its peer gets a custom GTK layout whose measure calls <c>MeasureOverride</c> and whose allocate calls
/// <c>ArrangeOverride</c>, then places the template root (and any other child widget) at the rectangle the override
/// arranged it in. Only a peer whose widget is a plain <c>Gtk.Box</c> (<c>Control</c>, <c>ContentControl</c>,
/// <c>UserControl</c>) can take the layout; a control with a native widget keeps its own.
/// </summary>
sealed class ControlLayoutHost
{
	static readonly ConditionalWeakTable<Gtk.Widget, ControlLayoutHost> _hosts =
		new ConditionalWeakTable<Gtk.Widget, ControlLayoutHost>();

	readonly Control _control;

	ControlLayoutHost(Control control) => _control = control;

	/// <summary>The host of a widget, or null when the widget is not hosted.</summary>
	internal static ControlLayoutHost? Of(Gtk.Widget widget) => _hosts.TryGetValue(widget, out var host) ? host : null;

	/// <summary>Installs the layout on the control's peer widget once created; false when the peer cannot take it.</summary>
	internal static bool TryAttach(Control control)
	{
		var peer = control.Peer;
		if (peer.GetType() != typeof(Wpf.Controls.ContentControl))
			return false;
		var host = new ControlLayoutHost(control);
		if (peer.IsWidgetCreated)
			host.Install(peer.Widget);
		else
			peer.WidgetCreatedHook += host.Install;
		return true;
	}

	void Install(Gtk.Widget widget)
	{
		var layout = HostLayoutCallbacks.Create();
		if (layout == null || widget.GetType() != typeof(Gtk.Box))
			return;
		widget.LayoutManager = layout;
		_hosts.Add(widget, this);
	}

	/// <summary>GTK measure: the natural size is what <c>MeasureOverride</c> returns for the other axis' size.</summary>
	internal void Request(Gtk.Orientation orientation, int forSize, out int minimum, out int natural)
	{
		bool horizontal = orientation == Gtk.Orientation.Horizontal;
		var peer = _control.Peer;
		double width = !horizontal && forSize >= 0 ? forSize : double.PositiveInfinity;
		double height = horizontal && forSize >= 0 ? forSize : double.PositiveInfinity;
		Size desired;
		using (LayoutScope.Enter())
			desired = _control.InvokeMeasureOverride(new Size(width, height));
		double content = horizontal ? desired.Width : desired.Height;
		double explicitSize = horizontal ? peer.Width : peer.Height;
		double lo = horizontal ? peer.MinWidth : peer.MinHeight;
		double hi = horizontal ? peer.MaxWidth : peer.MaxHeight;
		double wanted = Math.Max(lo, Math.Min(double.IsNaN(explicitSize) ? content : explicitSize, hi));
		natural = double.IsNaN(wanted) || wanted <= 0 ? 0 : (int)Math.Min(Math.Ceiling(wanted - 1e-6), 100000);
		minimum = 0;
	}

	/// <summary>GTK allocate: measure and arrange for the allocated size, then place the child widgets.</summary>
	internal void Place(int width, int height)
	{
		var size = new Size(width, height);
		using (LayoutScope.Enter())
		{
			_control.InvokeMeasureOverride(size);
			_control.InvokeArrangeOverride(size);
		}
		var host = _control.Peer.Widget;
		var root = _control.TemplateRoot?.Peer;
		for (var child = host.FirstChild; child != null; child = child.NextSibling)
		{
			if (!child.Visible)
				continue;
			if (root != null && ReferenceEquals(child, root.Widget) && root.HasBackingWidget)
			{
				var rect = ChildPlacement.Widget(root, root.ArrangeRect);
				var origin = new Graphene.Point().Init((float)rect.X, (float)rect.Y);
				child.Allocate((int)Math.Round(rect.Width), (int)Math.Round(rect.Height), -1,
					new Gsk.Transform().Translate(origin));
			}
			else
				child.Allocate(width, height, -1, null);
		}
	}
}
