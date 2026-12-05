using System;
using System.IO;
using System.Threading.Tasks;
using global::Windows.Foundation;
using global::Windows.Storage.Streams;
using WpfMedia = System.Windows.Media;
using WpfImaging = System.Windows.Media.Imaging;

namespace Microsoft.UI.Xaml.Media.Imaging;

public partial class BitmapSource
{
	WpfMedia.ImageSource? _streamPeer;

	internal override WpfMedia.ImageSource? PeerSource => _streamPeer;

	/// <summary>
	/// Decodes the image in <paramref name="streamSource"/> (PNG, JPEG, GIF, BMP or TIFF; read from the start of
	/// the stream) and shows it. The stream is read before the call returns.
	/// </summary>
	/// <exception cref="ArgumentNullException"><paramref name="streamSource"/> is null.</exception>
	/// <exception cref="ArgumentException">The stream holds no image the layer can decode.</exception>
	public void SetSource(IRandomAccessStream streamSource)
	{
		if (streamSource == null)
			throw new ArgumentNullException(nameof(streamSource));
		var error = TryDecode(streamSource, out var decoded);
		if (error != null)
		{
			OnStreamFailed(error);
			return;
		}
		OnStreamDecoded(decoded!);
	}

	/// <summary>
	/// <see cref="SetSource"/> as an action. Fallback: the decode runs on the calling thread (the image objects are
	/// bound to the UI thread), so the returned action is already complete; a bad stream faults it.
	/// </summary>
	public IAsyncAction SetSourceAsync(IRandomAccessStream streamSource)
	{
		if (streamSource == null)
			throw new ArgumentNullException(nameof(streamSource));
		try
		{
			SetSource(streamSource);
			return Async.FromTask(Task.CompletedTask);
		}
		catch (ArgumentException e)
		{
			return Async.FromTask(Task.FromException(e));
		}
	}

	internal void SetPeer(WpfMedia.ImageSource peer)
	{
		_streamPeer = peer;
		RaisePeerSourceChanged();
	}

	/// <summary>An image was decoded from a stream: this is what the source shows now.</summary>
	internal virtual void OnStreamDecoded(WpfImaging.BitmapSource decoded)
	{
		_streamPeer = decoded;
		PixelWidth = decoded.PixelWidth;
		PixelHeight = decoded.PixelHeight;
		RaisePeerSourceChanged();
	}

	/// <summary>The stream held no image. The base source throws; BitmapImage reports ImageFailed instead.</summary>
	internal virtual void OnStreamFailed(string message) => throw new ArgumentException(message);

	internal static string? TryDecode(IRandomAccessStream stream, out WpfImaging.BitmapSource? decoded)
	{
		decoded = null;
		try
		{
			stream.Seek(0);
			using var memory = new MemoryStream();
			stream.AsStream().CopyTo(memory);
			memory.Position = 0;
			var image = new WpfImaging.BitmapImage();
			image.BeginInit();
			image.StreamSource = memory;
			image.CacheOption = WpfImaging.BitmapCacheOption.OnLoad;
			image.EndInit();
			if (image.PixelWidth <= 0 || image.PixelHeight <= 0)
				return "The stream does not contain an image the layer can decode.";
			decoded = image;
			return null;
		}
		catch (Exception e) when (e is IOException or NotSupportedException or ArgumentException
			or InvalidOperationException or FormatException)
		{
			return "The stream does not contain an image the layer can decode: " + e.Message;
		}
	}
}

public sealed partial class BitmapImage
{
	internal override void OnStreamDecoded(WpfImaging.BitmapSource decoded)
	{
		ResetAnimation();
		_peer = decoded;
		PixelWidth = decoded.PixelWidth;
		PixelHeight = decoded.PixelHeight;
		RaisePeerSourceChanged();
		Complete(null);
	}

	internal override void OnStreamFailed(string message)
	{
		ResetAnimation();
		_peer = null;
		PixelWidth = PixelHeight = 0;
		RaisePeerSourceChanged();
		Complete(message);
	}
}
