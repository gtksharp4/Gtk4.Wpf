using System;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using global::Windows.Foundation;
using global::Windows.Storage.Streams;
using WpfMedia = System.Windows.Media;
using WpfImaging = System.Windows.Media.Imaging;

namespace Microsoft.UI.Xaml.Media.Imaging;

/// <summary>
/// A bitmap of the pixels GTK draws for an element. The element has to be in a window that is shown: the pixels are
/// what its widget renders. Fallback: <see cref="RenderAsync(UIElement)"/> renders on the calling thread (widgets
/// are bound to the UI thread), so the action it returns is already complete.
/// </summary>
public sealed class RenderTargetBitmap : ImageSource
{
	WpfMedia.ImageSource? _peer;
	byte[]? _pixels;

	public RenderTargetBitmap()
	{
	}

	public static DependencyProperty PixelHeightProperty { get; } = DependencyProperty.Register(
		nameof(PixelHeight), typeof(int), typeof(RenderTargetBitmap), new PropertyMetadata(0));

	public static DependencyProperty PixelWidthProperty { get; } = DependencyProperty.Register(
		nameof(PixelWidth), typeof(int), typeof(RenderTargetBitmap), new PropertyMetadata(0));

	/// <summary>The height of the last render, in pixels (0 before the first).</summary>
	public int PixelHeight => (int)GetValue(PixelHeightProperty);

	/// <summary>The width of the last render, in pixels (0 before the first).</summary>
	public int PixelWidth => (int)GetValue(PixelWidthProperty);

	internal override WpfMedia.ImageSource? PeerSource => _peer;

	/// <summary>Renders <paramref name="element"/> at its size.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="element"/> is null.</exception>
	/// <exception cref="ArgumentException">The element is not in a window that is shown, or has no size.</exception>
	public IAsyncAction RenderAsync(UIElement element) => Render(element, null, null);

	/// <summary>Renders <paramref name="element"/> scaled to <paramref name="scaledWidth"/> by <paramref name="scaledHeight"/>.</summary>
	/// <exception cref="ArgumentOutOfRangeException">A size is negative.</exception>
	public IAsyncAction RenderAsync(UIElement element, int scaledWidth, int scaledHeight)
	{
		if (scaledWidth < 0)
			throw new ArgumentOutOfRangeException(nameof(scaledWidth));
		if (scaledHeight < 0)
			throw new ArgumentOutOfRangeException(nameof(scaledHeight));
		return Render(element, scaledWidth, scaledHeight);
	}

	/// <summary>The pixels of the last render: BGRA, 8 bits per channel, premultiplied alpha, rows without padding.</summary>
	public IAsyncOperation<IBuffer> GetPixelsAsync()
	{
		if (_pixels == null)
			return Async.FromTask(Task.FromException<IBuffer>(
				new InvalidOperationException("The bitmap has not been rendered yet.")));
		return Async.FromTask(Task.FromResult<IBuffer>(((byte[])_pixels.Clone()).AsBuffer()));
	}

	IAsyncAction Render(UIElement element, int? scaledWidth, int? scaledHeight)
	{
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		var widget = element.Peer.Widget;
		int width = widget.Width, height = widget.Height;
		if (!widget.IsMapped || width <= 0 || height <= 0)
			throw new ArgumentException("The element is not in a window that is shown.", nameof(element));
		// Both zero (or omitted) asks for the natural size; one zero keeps the aspect ratio of the element.
		int sw = scaledWidth ?? 0, sh = scaledHeight ?? 0;
		int pixelWidth = sw > 0 ? sw : sh > 0 ? Math.Max(1, (int)Math.Round((double)sh * width / height)) : width;
		int pixelHeight = sh > 0 ? sh : sw > 0 ? Math.Max(1, (int)Math.Round((double)sw * height / width)) : height;
		var pixels = WidgetCapture.Capture(widget, pixelWidth, pixelHeight)
			?? throw new ArgumentException("The element is not in a window that is shown.", nameof(element));
		_pixels = pixels;
		SetValue(PixelWidthProperty, pixelWidth);
		SetValue(PixelHeightProperty, pixelHeight);
		var bitmap = WpfImaging.BitmapSource.Create(pixelWidth, pixelHeight, 96, 96, WpfMedia.PixelFormats.Bgra32, null,
			Straight(pixels), pixelWidth * 4);
		bitmap.Freeze();
		_peer = bitmap;
		RaisePeerSourceChanged();
		return Async.FromTask(Task.CompletedTask);
	}

	static byte[] Straight(byte[] premultiplied)
	{
		var result = new byte[premultiplied.Length];
		for (int i = 0; i < premultiplied.Length; i += 4)
		{
			byte a = premultiplied[i + 3];
			result[i + 3] = a;
			if (a == 0)
				continue;
			for (int c = 0; c < 3; c++)
				result[i + c] = (byte)Math.Min(255, premultiplied[i + c] * 255 / a);
		}
		return result;
	}
}
