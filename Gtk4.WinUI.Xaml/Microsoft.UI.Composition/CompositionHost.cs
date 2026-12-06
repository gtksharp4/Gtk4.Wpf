using System;
using System.Linq;
using System.Windows.Documents;
using Wpf = System.Windows;

namespace Microsoft.UI.Composition;

/// <summary>
/// Draws a visual tree over an element: an adorner whose widget is a drawing area that covers the element and
/// paints the root visual with Cairo. The adorner sits in the window's adorner layer, so it needs the element to be
/// in a window; until then (and after it leaves) the tree is kept and nothing is drawn.
/// </summary>
sealed class CompositionHost : Adorner
{
	Gtk.DrawingArea? _area;
	AdornerLayer? _layer;
	bool _installed;

	static readonly global::System.Collections.Generic.List<WeakReference<CompositionHost>> Live =
		new global::System.Collections.Generic.List<WeakReference<CompositionHost>>();

	public CompositionHost(Wpf.UIElement element) : base(element)
	{
		IsHitTestVisible = false;
		lock (Live)
		{
			Live.RemoveAll(w => !w.TryGetTarget(out _));
			Live.Add(new WeakReference<CompositionHost>(this));
		}
		if (element is Wpf.FrameworkElement framework)
		{
			framework.Loaded += (s, e) => Install();
			framework.Unloaded += (s, e) => Uninstall();
		}
	}

	public Visual? Root { get; private set; }

	/// <summary>The visual of the element the host draws over; lights that target it reach the tree.</summary>
	internal Visual? OwnerVisual { get; set; }

	internal override bool IsWidgetCreated => _area != null;

	public void SetRoot(Visual? visual)
	{
		if (ReferenceEquals(Root, visual))
			return;
		if (Root != null)
			Root.Host = null;
		Root = visual;
		if (visual != null)
		{
			visual.Parent?.Children.Remove(visual);
			visual.Host?.Detach(visual);
			visual.Host = this;
		}
		Install();
		Invalidate();
	}

	/// <summary>The root visual moved into another tree: it is no longer drawn here.</summary>
	public void Detach(Visual visual)
	{
		if (ReferenceEquals(Root, visual))
		{
			Root = null;
			visual.Host = null;
			Invalidate();
		}
	}

	public void Invalidate() => _area?.QueueDraw();

	/// <summary>Queues a redraw of every host: a light reaches the visual trees through the elements it targets.</summary>
	public static void InvalidateAll()
	{
		CompositionHost[] hosts;
		lock (Live)
			hosts = Live.Select(w => w.TryGetTarget(out var h) ? h : null!).Where(h => h != null).ToArray();
		foreach (var host in hosts)
			host.Invalidate();
	}

	/// <summary>Adds the adorner to the layer of the window the element is in.</summary>
	public void Install()
	{
		if (_installed || Root == null)
			return;
		_layer = AdornerLayer.GetAdornerLayer(AdornedElement);
		if (_layer == null)
			return;
		_layer.Add(this);
		_installed = true;
	}

	public void Uninstall()
	{
		if (!_installed)
			return;
		_layer?.Remove(this);
		_layer = null;
		_installed = false;
	}

	protected override Gtk.Widget CreateWidget()
	{
		_area = new Gtk.DrawingArea { CanTarget = false };
		_area.DrawFunc = Wpf.CairoDrawFunc.Wrap((cr, width, height) =>
		{
			if (Root != null)
				CompositionRenderer.Paint(Root, cr, width, height);
		});
		return _area;
	}
}
