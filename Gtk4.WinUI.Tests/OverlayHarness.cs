using System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>A shown window with a grid and one button, for the overlay tests (never activated).</summary>
sealed class OverlayHarness : IDisposable
{
	public OverlayHarness(int width = 500, int height = 400)
	{
		Target = new Button
		{
			Content = "Target",
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(120, 160, 0, 0),
			Width = 100,
			Height = 32,
		};
		Root = new Grid();
		Root.Children.Add(Target);
		Window = new Window { NoActivate = true, Content = Root };
		Window.AppWindow.Resize(new SizeInt32(width, height));
		Window.Activate();
		Assert.True(LayoutHarness.Pump(() => Target.Peer.IsLoaded && Target.Peer.ActualWidth > 0 && Window.Visible),
			"The window was not shown and laid out.");
	}

	public Window Window { get; }

	public Grid Root { get; }

	public Button Target { get; }

	public XamlRoot XamlRoot => Target.XamlRoot;

	/// <summary>Pumps the loop until <paramref name="done"/> holds.</summary>
	public static bool Pump(Func<bool> done) => LayoutHarness.Pump(done);

	/// <summary>Lets pending layout and GTK allocation run.</summary>
	public static void Settle(UIElement element) =>
		Assert.True(LayoutHarness.Pump(() => element.Peer.ActualWidth > 0 && element.Peer.Widget.IsMapped),
			"The element was not laid out.");

	public void Dispose() => Window.Close();
}

static class OverlayAssert
{
	/// <summary>The GTK allocation of <paramref name="peer"/> in the coordinates of the window's overlay grid.</summary>
	public static Windows.Foundation.Rect Bounds(Window window, System.Windows.FrameworkElement peer)
	{
		Assert.True(peer.Widget.ComputeBounds(window.OverlayRoot.Widget, out var b), "no widget bounds");
		return new Windows.Foundation.Rect(b.X, b.Y, b.Width, b.Height);
	}
}
