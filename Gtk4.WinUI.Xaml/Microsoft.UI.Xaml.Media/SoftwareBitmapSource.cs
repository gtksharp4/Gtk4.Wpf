using System;
using System.Threading.Tasks;
using global::Windows.Foundation;
using global::Windows.Graphics.Imaging;
using WpfMedia = System.Windows.Media;
using WpfImaging = System.Windows.Media.Imaging;

namespace Microsoft.UI.Xaml.Media.Imaging;

/// <summary>
/// An image source that shows a <see cref="SoftwareBitmap"/>. The bitmap must be <c>Bgra8</c> with premultiplied or
/// ignored alpha (the formats WinUI accepts). The source shows a copy of the pixels taken when
/// <see cref="SetBitmapAsync"/> is called; later changes of the bitmap are not shown.
/// </summary>
public sealed class SoftwareBitmapSource : ImageSource, IDisposable
{
	WpfMedia.ImageSource? _peer;

	public SoftwareBitmapSource()
	{
	}

	internal override WpfMedia.ImageSource? PeerSource => _peer;

	/// <summary>
	/// Shows the bitmap; null clears the image. Fallback: the pixels are copied on the calling thread (the image
	/// objects are bound to the UI thread), so the returned action is already complete; a bitmap in an unsupported
	/// format faults it.
	/// </summary>
	public IAsyncAction SetBitmapAsync(SoftwareBitmap softwareBitmap)
	{
		try
		{
			SetBitmap(softwareBitmap);
			return Async.FromTask(Task.CompletedTask);
		}
		catch (ArgumentException e)
		{
			return Async.FromTask(Task.FromException(e));
		}
		catch (ObjectDisposedException e)
		{
			return Async.FromTask(Task.FromException(e));
		}
	}

	void SetBitmap(SoftwareBitmap? bitmap)
	{
		if (bitmap == null)
		{
			Show(null);
			return;
		}
		if (bitmap.BitmapPixelFormat != BitmapPixelFormat.Bgra8
			|| (bitmap.BitmapAlphaMode != BitmapAlphaMode.Premultiplied && bitmap.BitmapAlphaMode != BitmapAlphaMode.Ignore))
			throw new ArgumentException(
				"The bitmap must be Bgra8 with premultiplied or ignored alpha.", nameof(bitmap));
		var format = bitmap.BitmapAlphaMode == BitmapAlphaMode.Ignore ? WpfMedia.PixelFormats.Bgr32 : WpfMedia.PixelFormats.Pbgra32;
		var peer = WpfImaging.BitmapSource.Create(bitmap.PixelWidth, bitmap.PixelHeight, bitmap.DpiX, bitmap.DpiY,
			format, null, (byte[])bitmap.Pixels.Clone(), bitmap.PixelWidth * 4);
		peer.Freeze();
		Show(peer);
	}

	void Show(WpfMedia.ImageSource? peer)
	{
		_peer = peer;
		RaisePeerSourceChanged();
	}

	/// <summary>Clears the image.</summary>
	public void Dispose() => Show(null);
}
