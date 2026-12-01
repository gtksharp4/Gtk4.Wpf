using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.WindowSizing;

/// <summary>
/// WPF's Width/Height are the outer window size: on Windows 11 an invisible 8 px border left, right and bottom and a
/// 31 px caption, so a 320x320 window has a 304x281 client and a flat 31 px Windows caption.
/// </summary>
public class WindowFrameGtkTests : WpfGtkTestBase
{
	static WpfWindow Open(double width, double height)
	{
		var win = new WpfWindow { Width = width, Height = height, Title = "Frame", Content = new Border() };
		win.Show();
		GtkPump.Until(() => win.Widget.IsMapped && win.ActualHeight > 0);
		GtkPump.For(300);
		return win;
	}

	[Fact]
	public void The_client_area_is_Width_minus_16_by_Height_minus_39() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			var overlay = WpfWindow.ContentOverlayOf((Gtk.Window)win.Widget)!;
			Assert.Equal(304, overlay.Width);
			Assert.Equal(281, overlay.Height);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void ActualWidth_and_ActualHeight_report_the_outer_size() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			Assert.Equal(320, win.ActualWidth);
			Assert.Equal(320, win.ActualHeight);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_caption_is_31_px_flat_with_the_regular_left_aligned_title() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			var bar = Assert.IsType<Gtk.HeaderBar>(((Gtk.Window)win.Widget).Titlebar);
			Assert.Equal(31, bar.Height);
			Assert.True(bar.HasCssClass("wpf-caption"));
			var title = win.CaptionTitleLabel!;
			Assert.Equal("Frame", title.Text);
			Assert.Equal(0f, title.Xalign);
			win.Title = "Renamed";
			Assert.Equal("Renamed", title.Text);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_caption_icon_is_16_px() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			var bar = (Gtk.HeaderBar)((Gtk.Window)win.Widget).Titlebar!;
			Gtk.Image? icon = null;
			for (var child = bar.FirstChild; child != null && icon == null; child = child.NextSibling)
				icon = Find(child);
			Assert.NotNull(icon);
			Assert.Equal(16, icon!.WidthRequest);
			Assert.Equal(16, icon.HeightRequest);
		}
		finally { win.Close(); }
	});

	static Gtk.Image? Find(Gtk.Widget widget)
	{
		if (widget is Gtk.Image image && image.HasCssClass("titlebar-icon"))
			return image;
		for (var child = widget.FirstChild; child != null; child = child.NextSibling)
			if (Find(child) is { } found)
				return found;
		return null;
	}

	[Fact]
	public void The_default_icon_is_the_ApplicationIcon_of_the_executable()
	{
		Assert.SkipUnless(OperatingSystem.IsWindows(), "The apphost icon resource is only embedded on Windows.");
		string exe = Path.ChangeExtension(typeof(WindowFrameGtkTests).Assembly.Location, ".exe");
		var frame = ApplicationIconResource.Read(exe, 16);
		Assert.NotNull(frame);
		Assert.Equal(16, frame!.Width);
		Assert.Equal(16, frame.Height);
		Assert.NotNull(frame.Bgra);
		Assert.Contains(frame.Bgra!, b => b != 0);
	}

	[Fact]
	public void An_executable_without_an_icon_resource_has_no_application_icon()
	{
		// The managed library has no RT_GROUP_ICON resource.
		Assert.Null(ApplicationIconResource.Read(typeof(object).Assembly.Location, 16));
	}

	[Fact]
	public void A_DIB_frame_decodes_to_BGRA_with_the_AND_mask_as_alpha()
	{
		// 2x2, 24 bpp (stride 8), bottom-up: row0 (bottom) red, blue; row1 (top) green, white. Mask: top-right clear.
		var dib = new byte[40 + 16 + 8];
		BitConverter.GetBytes(40).CopyTo(dib, 0);
		BitConverter.GetBytes(2).CopyTo(dib, 4);
		BitConverter.GetBytes(4).CopyTo(dib, 8);
		BitConverter.GetBytes((short)1).CopyTo(dib, 12);
		BitConverter.GetBytes((short)24).CopyTo(dib, 14);
		new byte[] { 0, 0, 255, 255, 0, 0, 0, 0 }.CopyTo(dib, 40);
		new byte[] { 0, 255, 0, 255, 255, 255, 0, 0 }.CopyTo(dib, 48);
		dib[56] = 0x00; // bottom row mask
		dib[60] = 0x40; // top row mask: pixel 1 transparent
		var frame = ApplicationIconResource.Decode(dib)!;
		Assert.Equal(2, frame.Width);
		Assert.Equal(2, frame.Height);
		Assert.Equal(new byte[] { 0, 255, 0, 255 }, frame.Bgra![0..4]);
		Assert.Equal(new byte[] { 255, 255, 255, 0 }, frame.Bgra![4..8]);
		Assert.Equal(new byte[] { 0, 0, 255, 255 }, frame.Bgra![8..12]);
		Assert.Equal(new byte[] { 255, 0, 0, 255 }, frame.Bgra![12..16]);
	}
}
