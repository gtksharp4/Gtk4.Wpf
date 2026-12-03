using System;
using Windows.Foundation;

namespace Microsoft.UI.Xaml;

/// <summary>The host of a tree of elements: here, the content area of a <see cref="Window"/>.</summary>
public sealed class XamlRoot
{
	TypedEventHandler<XamlRoot, XamlRootChangedEventArgs>? _changed;

	internal XamlRoot(Window window)
	{
		Window = window;
		window.Peer.SizeChanged += (s, e) => _changed?.Invoke(this, new XamlRootChangedEventArgs());
		window.Peer.IsVisibleChanged += (s, e) => _changed?.Invoke(this, new XamlRootChangedEventArgs());
	}

	internal Window Window { get; }

	public UIElement Content => Window.Content;

	public bool IsHostVisible => Window.Visible;

	/// <summary>Always 1: the layer does not scale for high-DPI displays yet.</summary>
	public double RasterizationScale => 1.0;

	public Size Size => new Size(Math.Max(0.0, Window.Peer.ActualWidth), Math.Max(0.0, Window.Peer.ActualHeight));

	public event TypedEventHandler<XamlRoot, XamlRootChangedEventArgs> Changed
	{
		add => _changed += value;
		remove => _changed -= value;
	}
}

public sealed class XamlRootChangedEventArgs
{
	internal XamlRootChangedEventArgs()
	{
	}
}
