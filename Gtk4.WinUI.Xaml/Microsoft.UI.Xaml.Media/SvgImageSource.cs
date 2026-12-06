using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using global::Windows.Foundation;
using global::Windows.Storage.Streams;
using WpfMedia = System.Windows.Media;
using WpfImaging = System.Windows.Media.Imaging;

namespace Microsoft.UI.Xaml.Media.Imaging;

/// <summary>How an <see cref="SvgImageSource"/> load ended.</summary>
public enum SvgImageSourceLoadStatus
{
	Success = 0,
	NetworkError = 1,
	InvalidFormat = 2,
	Other = 3,
}

public sealed class SvgImageSourceOpenedEventArgs
{
	internal SvgImageSourceOpenedEventArgs()
	{
	}
}

public sealed class SvgImageSourceFailedEventArgs
{
	internal SvgImageSourceFailedEventArgs(SvgImageSourceLoadStatus status)
	{
		Status = status;
	}

	public SvgImageSourceLoadStatus Status { get; }
}

/// <summary>
/// An image source that draws an SVG document. The document is rasterized once, at <see cref="RasterizePixelWidth"/>
/// by <see cref="RasterizePixelHeight"/> (one of them alone keeps the aspect ratio; none or 0 means the size the
/// document declares): unlike WinUI the layer does not re-rasterize when an element draws it larger. It uses GtkSvg
/// (GTK 4.20 and later) or the gdk-pixbuf SVG loader; where neither exists the load ends with OpenFailed and
/// <see cref="SvgImageSourceLoadStatus.Other"/>. A document that is not SVG ends with
/// <see cref="SvgImageSourceLoadStatus.InvalidFormat"/>. Only file, ms-appx and relative URIs load.
/// </summary>
public class SvgImageSource : ImageSource
{
	TypedEventHandler<SvgImageSource, SvgImageSourceOpenedEventArgs>? _opened;
	TypedEventHandler<SvgImageSource, SvgImageSourceFailedEventArgs>? _failed;
	WpfMedia.ImageSource? _peer;
	byte[]? _document;
	bool _pending;
	SvgImageSourceLoadStatus _status;

	public SvgImageSource()
	{
	}

	public SvgImageSource(Uri uriSource)
	{
		UriSource = uriSource;
	}

	public static DependencyProperty RasterizePixelHeightProperty { get; } = DependencyProperty.Register(
		nameof(RasterizePixelHeight), typeof(double), typeof(SvgImageSource), new PropertyMetadata(0.0));

	public static DependencyProperty RasterizePixelWidthProperty { get; } = DependencyProperty.Register(
		nameof(RasterizePixelWidth), typeof(double), typeof(SvgImageSource), new PropertyMetadata(0.0));

	public static DependencyProperty UriSourceProperty { get; } = DependencyProperty.Register(
		nameof(UriSource), typeof(Uri), typeof(SvgImageSource), new PropertyMetadata(null!));

	public double RasterizePixelHeight
	{
		get => (double)GetValue(RasterizePixelHeightProperty);
		set => SetValue(RasterizePixelHeightProperty, value);
	}

	public double RasterizePixelWidth
	{
		get => (double)GetValue(RasterizePixelWidthProperty);
		set => SetValue(RasterizePixelWidthProperty, value);
	}

	public Uri UriSource
	{
		get => (Uri)GetValue(UriSourceProperty);
		set => SetValue(UriSourceProperty, value);
	}

	public event TypedEventHandler<SvgImageSource, SvgImageSourceOpenedEventArgs> Opened
	{
		add
		{
			_opened += value;
			DeliverIfNoQueue();
		}
		remove => _opened -= value;
	}

	public event TypedEventHandler<SvgImageSource, SvgImageSourceFailedEventArgs> OpenFailed
	{
		add
		{
			_failed += value;
			DeliverIfNoQueue();
		}
		remove => _failed -= value;
	}

	internal override WpfMedia.ImageSource? PeerSource => _peer;

	/// <summary>
	/// Loads the SVG document in <paramref name="streamSource"/>. Fallback: the load runs on the calling thread (the
	/// image objects are bound to the UI thread), so the returned operation is already complete.
	/// </summary>
	public IAsyncOperation<SvgImageSourceLoadStatus> SetSourceAsync(IRandomAccessStream streamSource)
	{
		if (streamSource == null)
			throw new ArgumentNullException(nameof(streamSource));
		byte[] bytes;
		try
		{
			streamSource.Seek(0);
			using var memory = new MemoryStream();
			streamSource.AsStream().CopyTo(memory);
			bytes = memory.ToArray();
		}
		catch (IOException)
		{
			return Async.FromTask(Task.FromResult(Finish(null, SvgImageSourceLoadStatus.Other)));
		}
		return Async.FromTask(Task.FromResult(Open(bytes)));
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == UriSourceProperty)
			LoadUri();
		else if (dp == RasterizePixelWidthProperty || dp == RasterizePixelHeightProperty)
		{
			if (_document != null)
				Open(_document);
		}
	}

	void LoadUri()
	{
		var uri = UriSource;
		if (uri == null)
		{
			_document = null;
			_peer = null;
			RaisePeerSourceChanged();
			return;
		}
		byte[] bytes;
		try
		{
			string path = BitmapImage.ResolvePath(uri);
			if (!File.Exists(path))
			{
				Finish(null, SvgImageSourceLoadStatus.Other);
				return;
			}
			bytes = File.ReadAllBytes(path);
		}
		catch (NotSupportedException)
		{
			Finish(null, SvgImageSourceLoadStatus.NetworkError);
			return;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or UriFormatException)
		{
			Finish(null, SvgImageSourceLoadStatus.Other);
			return;
		}
		Open(bytes);
	}

	SvgImageSourceLoadStatus Open(byte[] document)
	{
		_document = document;
		XElement root;
		try
		{
			root = XDocument.Parse(global::System.Text.Encoding.UTF8.GetString(document)).Root!;
		}
		catch (global::System.Xml.XmlException)
		{
			return Finish(null, SvgImageSourceLoadStatus.InvalidFormat);
		}
		if (root.Name.LocalName != "svg")
			return Finish(null, SvgImageSourceLoadStatus.InvalidFormat);
		var size = SvgRasterizer.IntrinsicSize(root);
		double width = RasterizePixelWidth, height = RasterizePixelHeight;
		bool hasW = width > 0 && !double.IsInfinity(width), hasH = height > 0 && !double.IsInfinity(height);
		var (iw, ih) = size ?? (hasW ? width : 100.0, hasH ? height : 100.0);
		if (!hasW && !hasH) { width = iw; height = ih; }
		else if (!hasW) width = height * iw / ih;
		else if (!hasH) height = width * ih / iw;
		int pixelWidth = Math.Max(1, (int)Math.Ceiling(width)), pixelHeight = Math.Max(1, (int)Math.Ceiling(height));
		if (!SvgRasterizer.IsAvailable)
			return Finish(null, SvgImageSourceLoadStatus.Other);
		var pixels = SvgRasterizer.Render(document, pixelWidth, pixelHeight);
		if (pixels == null)
			return Finish(null, SvgImageSourceLoadStatus.Other);
		var bitmap = WpfImaging.BitmapSource.Create(pixelWidth, pixelHeight, 96, 96, WpfMedia.PixelFormats.Bgra32, null,
			Unpremultiply(pixels), pixelWidth * 4);
		bitmap.Freeze();
		return Finish(bitmap, SvgImageSourceLoadStatus.Success);
	}

	static byte[] Unpremultiply(byte[] pixels)
	{
		var result = new byte[pixels.Length];
		for (int i = 0; i < pixels.Length; i += 4)
		{
			byte a = pixels[i + 3];
			result[i + 3] = a;
			if (a == 0)
				continue;
			for (int c = 0; c < 3; c++)
				result[i + c] = (byte)Math.Min(255, pixels[i + c] * 255 / a);
		}
		return result;
	}

	SvgImageSourceLoadStatus Finish(WpfMedia.ImageSource? peer, SvgImageSourceLoadStatus status)
	{
		_peer = peer;
		_status = status;
		RaisePeerSourceChanged();
		_pending = true;
		var queue = DispatcherQueue;
		if (queue == null || !queue.TryEnqueue(Deliver))
			Deliver();
		return status;
	}

	void DeliverIfNoQueue()
	{
		if (_pending && DispatcherQueue == null)
			Deliver();
	}

	// The outcome is delivered through the dispatcher queue so a handler added right after the URI was set hears it.
	void Deliver()
	{
		if (!_pending)
			return;
		if (_status == SvgImageSourceLoadStatus.Success)
		{
			if (_opened == null) return;
			_pending = false;
			_opened(this, new SvgImageSourceOpenedEventArgs());
		}
		else
		{
			if (_failed == null) return;
			_pending = false;
			_failed(this, new SvgImageSourceFailedEventArgs(_status));
		}
	}
}
