using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Open popups of overlays, GIF block parsing, command property, translation-only transforms, GIF lifetime.</summary>
public class CoverageReviewFixTests : GtkTestBase
{
	[Fact]
	public void A_ContentDialog_and_a_Flyout_are_reported_as_open_popups()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			Assert.Empty(VisualTreeHelper.GetOpenPopupsForXamlRoot(h.XamlRoot));
			var flyout = new Flyout { Content = new Border { Width = 100, Height = 40 } };
			flyout.ShowAt(h.Target);
			var open = VisualTreeHelper.GetOpenPopups(h.Window);
			Assert.Single(open);
			flyout.Hide();
			Assert.Empty(VisualTreeHelper.GetOpenPopups(h.Window));

			var dialog = new ContentDialog { XamlRoot = h.XamlRoot, Title = "T", CloseButtonText = "Close" };
			_ = dialog.ShowAsync();
			var popup = Assert.Single(VisualTreeHelper.GetOpenPopupsForXamlRoot(h.XamlRoot));
			Assert.Same(dialog, popup.Child);
			Assert.True(popup.IsOpen);
			dialog.Hide();
			Assert.Empty(VisualTreeHelper.GetOpenPopups(h.Window));
		});
	}

	[Fact]
	public void Closing_a_window_with_an_open_overlay_drops_its_popup_entries()
	{
		Run(() =>
		{
			var h = new OverlayHarness();
			var window = h.Window;
			var flyout = new Flyout { Content = new Border { Width = 100, Height = 40 } };
			flyout.ShowAt(h.Target);
			Assert.Single(VisualTreeHelper.GetOpenPopups(window));
			window.Close();
			Assert.Empty(VisualTreeHelper.GetOpenPopups(window));
		});
	}

	[Fact]
	public void Frame_delays_ignore_bytes_inside_colour_tables_and_image_data()
	{
		// The two colours of the global table start with 0x21 0xF9 0x04, and the first frame's image data holds it too.
		var gif = new byte[]
		{
			(byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a', 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00,
			0x21, 0xF9, 0x04, 0x00, 0x00, 0x00,
			0x21, 0xF9, 0x04, 0x00, 0x03, 0x00, 0x00, 0x00,
			0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0x02,
			0x08, 0x21, 0xF9, 0x04, 0x00, 0x63, 0x00, 0x00, 0x00, 0x00,
			0x21, 0xF9, 0x04, 0x00, 0x05, 0x00, 0x00, 0x00,
			0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0x02, 0x02, 0x44, 0x01, 0x00,
			0x3B,
		};
		var delays = BitmapImage.FrameDelays(gif);
		Assert.Equal(new[] { 30, 50 }, delays);
	}

	[Fact]
	public void XamlUICommand_KeyboardAccelerators_property_and_CLR_property_are_the_same_list()
	{
		var command = new XamlUICommand();
		Assert.Same(command.KeyboardAccelerators, command.GetValue(XamlUICommand.KeyboardAcceleratorsProperty));
	}

	[Fact]
	public void TransformToVisual_is_right_in_the_turn_a_translation_is_set()
	{
		Run(() =>
		{
			var rect = new Rectangle { Width = 50, Height = 40 };
			Canvas.SetLeft(rect, 30);
			Canvas.SetTop(rect, 20);
			var canvas = new Canvas { Width = 300, Height = 200 };
			canvas.Children.Add(rect);
			var window = new Window { NoActivate = true, Content = canvas };
			window.Activate();
			Assert.True(Pump(() => rect.Peer.ActualWidth > 0 && rect.Peer.Widget.IsMapped), "not laid out");
			rect.RenderTransform = new TranslateTransform { X = 5, Y = 7 };
			var at = rect.TransformToVisual(canvas).TransformPoint(new Point(0, 0));
			Assert.Equal(35, at.X, 0.5);
			Assert.Equal(27, at.Y, 0.5);
			Pump(() => false, 400);
			at = rect.TransformToVisual(canvas).TransformPoint(new Point(0, 0));
			Assert.Equal(35, at.X, 0.5);
			Assert.Equal(27, at.Y, 0.5);
			window.Close();
		});
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	static WeakReference LoadUnreferencedGif(string path)
	{
		var image = new BitmapImage { UriSource = new Uri(path) };
		Assert.True(image.IsPlaying);
		return new WeakReference(image);
	}

	[Fact]
	public void A_playing_GIF_that_nothing_references_is_collected_and_its_timer_stops()
	{
		Run(() =>
		{
			string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gtk4winui-" + Guid.NewGuid().ToString("N") + ".gif");
			File.WriteAllBytes(path, InputCursorAndMediaTests.TwoFrameGif);
			try
			{
				var weak = LoadUnreferencedGif(path);
				bool collected = Pump(() =>
				{
					GC.Collect();
					GC.WaitForPendingFinalizers();
					return !weak.IsAlive;
				}, 3000);
				Assert.True(collected, "the playing GIF is kept alive by its timer");
			}
			finally
			{
				File.Delete(path);
			}
		});
	}
}
