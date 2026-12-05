using System;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>SoftwareBitmap.CopyToBuffer and Clipboard.SetContentWithOptions.</summary>
public class SoftwareBitmapBufferTests : GtkTestBase
{
	[Fact]
	public void CopyToBuffer_copies_the_pixels_and_sets_the_length()
	{
		Run(() =>
		{
			var source = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };
			var bitmap = SoftwareBitmap.FromPixels(source, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, 2, 1, 96, 96);
			var buffer = new Windows.Storage.Streams.Buffer(16);
			bitmap.CopyToBuffer(buffer);
			Assert.Equal(8u, buffer.Length);
			Assert.Equal(source, buffer.ToArray());
		});
	}

	[Fact]
	public void CopyToBuffer_rejects_a_buffer_that_is_too_small_and_a_null_buffer()
	{
		Run(() =>
		{
			var bitmap = new SoftwareBitmap(BitmapPixelFormat.Bgra8, 2, 2);
			Assert.Throws<ArgumentException>(() => bitmap.CopyToBuffer(new Windows.Storage.Streams.Buffer(4)));
			Assert.Throws<ArgumentNullException>(() => bitmap.CopyToBuffer(null!));
		});
	}

	[Fact]
	public void SetContentWithOptions_places_the_content_and_reports_success()
	{
		Run(() =>
		{
			var package = new DataPackage();
			package.SetText("with options");
			Assert.True(Clipboard.SetContentWithOptions(package, new ClipboardContentOptions()));
			Assert.Contains(StandardDataFormats.Text, Clipboard.GetContent().AvailableFormats);
			Clipboard.Clear();
		});
	}
}
