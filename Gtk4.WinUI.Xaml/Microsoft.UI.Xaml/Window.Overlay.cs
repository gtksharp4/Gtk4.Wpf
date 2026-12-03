using System.Runtime.CompilerServices;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The overlays of the window: popups, flyouts and dialogs share the window surface with the content. The first
/// overlay puts the content and the overlays into one grid; an overlay is a child of it, drawn above the content, and
/// covers only its own area unless it is a smoke or light-dismiss layer (a full-size layer would swallow every pick
/// over the content).
/// </summary>
public partial class Window
{
	static readonly ConditionalWeakTable<Wpf.Window, Window> _byPeer = new ConditionalWeakTable<Wpf.Window, Window>();

	WpfC.Grid? _overlayRoot;
	Wpf.UIElement? _hosted;
	XamlRoot? _xamlRoot;

	void RegisterPeerOwner() => _byPeer.Add(_peer, this);

	internal static Window? FromPeer(Wpf.Window peer) => _byPeer.TryGetValue(peer, out var window) ? window : null;

	internal XamlRoot XamlRoot => _xamlRoot ??= new XamlRoot(this);

	/// <summary>The overlays currently shown, bottom first.</summary>
	internal int OverlayCount => _overlayRoot == null ? 0 : _overlayRoot.Children.Count - (_hosted == null ? 0 : 1);

	/// <summary>The size of the area overlays are placed in.</summary>
	internal Wpf.Size OverlaySize
	{
		get
		{
			var area = _overlayRoot ?? _peer.Content as Wpf.FrameworkElement ?? _peer;
			return new Wpf.Size(
				area.ActualWidth > 0 ? area.ActualWidth : _peer.ActualWidth,
				area.ActualHeight > 0 ? area.ActualHeight : _peer.ActualHeight);
		}
	}

	/// <summary>
	/// The GTK allocation of <paramref name="element"/> in overlay coordinates (the managed arrange offsets leave out
	/// the margins a Grid applies). Measured against the window widget, so it also works before the first overlay
	/// moves the content into the overlay grid, which unmaps it until the next layout.
	/// </summary>
	internal Wpf.Rect RectInOverlay(Wpf.FrameworkElement element, global::Windows.Foundation.Point? at)
	{
		double x = 0, y = 0, width = element.ActualWidth, height = element.ActualHeight;
		var window = _peer.Widget;
		if (window != null && element.HasBackingWidget && element.Widget.IsMapped
			&& element.Widget.ComputeBounds(window, out var bounds))
		{
			double originX = 0, originY = 0;
			var area = _overlayRoot ?? _peer.Content as Wpf.FrameworkElement;
			if (area != null && area.HasBackingWidget && area.Widget.ComputeBounds(window, out var areaBounds))
			{
				originX = areaBounds.X;
				originY = areaBounds.Y;
			}
			x = bounds.X - originX;
			y = bounds.Y - originY;
			width = bounds.Width;
			height = bounds.Height;
		}
		if (at != null)
			return new Wpf.Rect(x + at.Value.X, y + at.Value.Y, 0, 0);
		return new Wpf.Rect(x, y, width, height);
	}

	/// <summary>The grid that holds the content and the overlays; created on first use.</summary>
	internal WpfC.Grid OverlayRoot
	{
		get
		{
			if (_overlayRoot == null)
			{
				var existing = _peer.Content as Wpf.UIElement;
				_peer.Content = null;
				_overlayRoot = new WpfC.Grid();
				_hosted = existing;
				if (existing != null)
					_overlayRoot.Children.Add(existing);
				_peer.Content = _overlayRoot;
			}
			return _overlayRoot;
		}
	}

	/// <summary>Shows <paramref name="overlay"/> above the content and the overlays shown before it.</summary>
	internal void AddOverlay(Wpf.UIElement overlay) => OverlayRoot.Children.Add(overlay);

	/// <summary>True when <paramref name="overlay"/> is the topmost overlay (key handling belongs to it alone).</summary>
	internal bool IsTopOverlay(Wpf.UIElement overlay) =>
		_overlayRoot != null && _overlayRoot.Children.Count > 0
		&& ReferenceEquals(_overlayRoot.Children[_overlayRoot.Children.Count - 1], overlay);

	internal void RemoveOverlay(Wpf.UIElement overlay) => _overlayRoot?.Children.Remove(overlay);

	/// <summary>Takes the hosted content out of the window (before it is placed again).</summary>
	void ReleaseHostedContent()
	{
		_peer.Content = null;
		if (_overlayRoot != null && _hosted != null)
			_overlayRoot.Children.Remove(_hosted);
		_hosted = null;
	}

	/// <summary>Puts <paramref name="element"/> into the window, below the overlays when there are any.</summary>
	void SetHostedContent(Wpf.UIElement? element)
	{
		if (_overlayRoot == null)
		{
			_peer.Content = element;
			return;
		}
		_hosted = element;
		if (element != null)
			_overlayRoot.Children.Insert(0, element);
		_peer.Content = _overlayRoot;
	}
}
