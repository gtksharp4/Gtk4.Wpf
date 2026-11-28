using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Lifecycle;

/// <summary>DpiChanged: OnDpiChanged on the window and every visual below it, and the routed event.</summary>
public class DpiChangedTests : WpfGtkTestBase
{
	sealed class Spy : Border
	{
		public readonly List<(DpiScale Old, DpiScale New)> Calls = new();

		protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi) => Calls.Add((oldDpi, newDpi));
	}

	static WpfWindow Open(UIElement content)
	{
		var w = new WpfWindow { Content = content, Width = 200, Height = 100 };
		w.Show();
		Assert.True(GtkPump.Until(() => w.Widget.IsMapped && (content is not FrameworkElement fe || fe.IsLoaded)),
			"window never mapped and loaded");
		return w;
	}

	[Fact]
	public void The_event_identity_is_shared_by_Window_and_Image()
	{
		Assert.Same(WpfWindow.DpiChangedEvent, Image.DpiChangedEvent);
		Assert.Equal(RoutingStrategy.Bubble, WpfWindow.DpiChangedEvent.RoutingStrategy);
		Assert.Same(WpfWindow.DpiChangedEvent, EventManager.GetRoutedEvent(typeof(Image), "DpiChanged"));
	}

	[Fact]
	public void A_scale_change_calls_OnDpiChanged_down_the_tree_and_raises_Window_DpiChanged() => Run(() =>
	{
		var spy = new Spy();
		var w = Open(spy);
		try
		{
			DpiChangedEventArgs? seen = null;
			object? sender = null;
			w.DpiChanged += (s, e) => { sender = s; seen = e; };
			var oldDpi = new DpiScale(1, 1);
			var newDpi = new DpiScale(2, 2);

			w.NotifyDpiChanged(oldDpi, newDpi);

			Assert.Equal(new[] { (oldDpi, newDpi) }, spy.Calls);
			Assert.Same(w, sender);
			Assert.NotNull(seen);
			Assert.Equal(2, seen!.NewDpi.PixelsPerDip);
			Assert.Equal(1, seen.OldDpi.PixelsPerDip);
			Assert.Same(WpfWindow.DpiChangedEvent, seen.RoutedEvent);
		}
		finally { w.Close(); }
	});

	[Fact]
	public void An_Image_raises_DpiChanged_for_a_scale_change_and_it_bubbles_to_the_window() => Run(() =>
	{
		var image = new Image();
		var w = Open(image);
		try
		{
			var onImage = new List<DpiChangedEventArgs>();
			var onWindow = new List<object?>();
			image.DpiChanged += (s, e) => onImage.Add(e);
			w.DpiChanged += (s, e) => onWindow.Add(e.OriginalSource);

			w.NotifyDpiChanged(new DpiScale(1, 1), new DpiScale(3, 3));

			var args = Assert.Single(onImage);
			Assert.Equal(3, args.NewDpi.PixelsPerDip);
			// The window's own raise plus the image's, bubbled.
			Assert.Equal(new object?[] { w, image }, onWindow);
		}
		finally { w.Close(); }
	});

	[Fact]
	public void An_Image_raises_DpiChanged_once_when_first_measured_with_the_old_and_new_scale_equal() => Run(() =>
	{
		var image = new Image();
		var seen = new List<DpiChangedEventArgs>();
		image.DpiChanged += (s, e) => seen.Add(e);
		var w = Open(image);
		try
		{
			var args = Assert.Single(seen);
			Assert.Equal(args.OldDpi.PixelsPerDip, args.NewDpi.PixelsPerDip);
			Assert.Equal(VisualTreeHelper.GetDpi(image).PixelsPerDip, args.NewDpi.PixelsPerDip);
		}
		finally { w.Close(); }
	});

	[Fact]
	public void A_scale_change_before_the_first_measure_suppresses_the_initial_raise() => Run(() =>
	{
		var image = new Image();
		var seen = new List<DpiChangedEventArgs>();
		image.DpiChanged += (s, e) => seen.Add(e);
		var w = new WpfWindow { Content = new Border { Child = image } };
		w.NotifyDpiChanged(new DpiScale(1, 1), new DpiScale(2, 2));
		Assert.Single(seen);
		w.Show();
		Assert.True(GtkPump.Until(() => w.Widget.IsMapped && image.IsLoaded), "window never mapped and loaded");
		try { Assert.Single(seen); }
		finally { w.Close(); }
	});
}
