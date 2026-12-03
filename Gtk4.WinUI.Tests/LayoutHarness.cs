using System;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Shows an element in a real window and measures where GTK really put its widgets.</summary>
sealed class LayoutHarness : IDisposable
{
	public LayoutHarness(FrameworkElement content, double width, double height)
	{
		Content = content;
		content.Width = width;
		content.Height = height;
		content.HorizontalAlignment = HorizontalAlignment.Left;
		content.VerticalAlignment = VerticalAlignment.Top;
		Window = new Window { NoActivate = true, Content = content };
		Window.Activate();
		Assert.True(Pump(() => Settled(content)), "The content was not shown and laid out.");
	}

	public Window Window { get; }

	public FrameworkElement Content { get; }

	static bool Settled(FrameworkElement e) => e.Peer.IsLoaded && e.Peer.Widget.IsMapped && e.Peer.ActualWidth > 0;

	/// <summary>
	/// The real GTK allocation of <paramref name="element"/> relative to the border box of the harness content
	/// (both measured against the window, since GTK reports a widget's children inside its CSS padding).
	/// </summary>
	public Rect Allocation(UIElement element)
	{
		var root = Window.Peer.Widget;
		Assert.True(element.Peer.Widget.ComputeBounds(root, out var b), "no widget bounds");
		Assert.True(Content.Peer.Widget.ComputeBounds(root, out var c), "no content bounds");
		return new Rect(b.X - c.X, b.Y - c.Y, b.Width, b.Height);
	}

	/// <summary>Pumps the loop until <paramref name="done"/> holds.</summary>
	public static bool Pump(Func<bool> done, int timeoutMs = 10000)
	{
		var end = DateTime.UtcNow.AddMilliseconds(timeoutMs);
		while (DateTime.UtcNow < end)
		{
			if (done())
				return true;
			if (Gtk.Application.EventsPending())
				Gtk.Application.RunIteration(false);
			else
				System.Threading.Thread.Sleep(5);
		}
		return done();
	}

	public void Dispose() => Window.Close();
}
