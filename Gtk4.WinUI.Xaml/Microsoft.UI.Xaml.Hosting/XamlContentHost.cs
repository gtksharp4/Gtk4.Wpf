using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Content;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Hosting;

/// <summary>
/// Shows XAML content where a <see cref="ContentIsland"/> sits. The content is drawn by the engine, not by the island's
/// composition visuals, so the host is an element in the overlay grid of the window the island is shown in. Its
/// margin and size are the island's position in the window client area and its size, it is collapsed while the site
/// is hidden or the island is not connected, disabled with the site and not hit-testable when the site does not
/// process pointer input. It follows <see cref="ContentIsland.StateChanged"/>.
/// </summary>
sealed partial class XamlContentHost : IDisposable
{
	readonly ContentIsland _island;
	readonly WpfC.Grid _host = new WpfC.Grid
	{
		HorizontalAlignment = Wpf.HorizontalAlignment.Left,
		VerticalAlignment = Wpf.VerticalAlignment.Top,
		Visibility = Wpf.Visibility.Collapsed,
		Focusable = false,
	};
	readonly global::Windows.Foundation.TypedEventHandler<ContentIsland, ContentIslandStateChangedEventArgs> _changed;
	UIElement? _content;
	Window? _window;
	bool _disposed;

	public XamlContentHost(ContentIsland island)
	{
		_island = island;
		_changed = (s, e) => Update();
		island.StateChanged += _changed;
		island.Closed += Dispose;
		RegisterFocus();
		Update();
	}

	/// <summary>The element in the overlay grid.</summary>
	public WpfC.Grid Element => _host;

	public UIElement? Content
	{
		get => _content;
		set
		{
			if (ReferenceEquals(_content, value))
				return;
			if (_content != null)
				_host.Children.Remove(_content.Peer);
			_content = value;
			if (value != null)
			{
				_host.Children.Add(value.Peer);
				(value as FrameworkElement)?.RefreshStylesInSubtree();
			}
		}
	}

	/// <summary>The window overlay that holds the host, or null.</summary>
	public Window? Window => _window;

	public void Update()
	{
		if (_disposed)
			return;
		var window = _island.IsConnected ? _island.RootWindow : null;
		if (!ReferenceEquals(window, _window))
		{
			_window?.RemoveOverlay(_host);
			_window = window;
			window?.AddOverlay(_host);
		}
		if (window == null || !_island.IsSiteVisible)
		{
			_host.Visibility = Wpf.Visibility.Collapsed;
			return;
		}
		var offset = _island.LocalToClientTransformMatrix;
		var size = _island.ActualSize;
		_host.Margin = new Wpf.Thickness(offset.M41, offset.M42, 0, 0);
		_host.Width = size.X;
		_host.Height = size.Y;
		_host.IsEnabled = _island.IsSiteEnabled;
		_host.IsHitTestVisible = _island.ProcessesPointerInput;
		_host.FlowDirection = _island.LayoutDirection == ContentLayoutDirection.RightToLeft
			? Wpf.FlowDirection.RightToLeft : Wpf.FlowDirection.LeftToRight;
		_host.Visibility = Wpf.Visibility.Visible;
	}

	/// <summary>
	/// Puts the hosts of <paramref name="window"/> in the order of its bridges, in the slots they take in the overlay
	/// grid, so that other overlays (popups, dialogs) keep their place.
	/// </summary>
	public static void ApplyZOrder(Window window, IReadOnlyList<WpfC.Grid> hostsBottomFirst)
	{
		var children = window.OverlayRoot.Children;
		var present = hostsBottomFirst.Where(h => children.Contains(h)).ToList();
		var slots = present.Select(h => children.IndexOf(h)).OrderBy(i => i).ToList();
		foreach (var host in present)
			children.Remove(host);
		for (int i = 0; i < present.Count; i++)
			children.Insert(Math.Min(slots[i], children.Count), present[i]);
	}

	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		_island.StateChanged -= _changed;
		_island.Closed -= Dispose;
		_window?.RemoveOverlay(_host);
		_window = null;
		Content = null;
	}
}
