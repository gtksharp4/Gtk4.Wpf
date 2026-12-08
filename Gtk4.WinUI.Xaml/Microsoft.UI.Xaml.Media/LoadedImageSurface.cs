using System;
using System.IO;
using Microsoft.UI.Composition;
using global::Windows.Foundation;
using global::Windows.Storage.Streams;
using WpfMedia = System.Windows.Media;
using WpfImaging = System.Windows.Media.Imaging;

namespace Microsoft.UI.Xaml.Media;

public enum LoadedImageSourceLoadStatus
{
	Success = 0,
	NetworkError = 1,
	InvalidFormat = 2,
	Other = 3,
}

/// <summary>The result of loading an image into a <see cref="LoadedImageSurface"/>.</summary>
public sealed class LoadedImageSourceLoadCompletedEventArgs
{
	internal LoadedImageSourceLoadCompletedEventArgs(LoadedImageSourceLoadStatus status)
	{
		Status = status;
	}

	public LoadedImageSourceLoadStatus Status { get; }
}

/// <summary>
/// An image decoded off the visual tree, which a <see cref="CompositionSurfaceBrush"/> draws. It loads from a
/// file (a ms-appx or file URI, or a relative path) or a stream; the load is finished when the call returns and
/// <see cref="LoadCompleted"/> is raised through the dispatcher queue, or, without one, when a handler is added.
/// Fallback: <see cref="DecodedPhysicalSize"/> equals <see cref="DecodedSize"/> (there is no rasterization scale
/// at decode time), and a URI that is not a file reports <see cref="LoadedImageSourceLoadStatus.Other"/>.
/// </summary>
public sealed class LoadedImageSurface : IDisposable, ICompositionSurface
{
	TypedEventHandler<LoadedImageSurface, LoadedImageSourceLoadCompletedEventArgs>? _completed;
	Action? _pixelsChanged;
	Cairo.ImageSurface? _image;
	LoadedImageSourceLoadStatus _status;
	bool _pending;
	bool _disposed;

	LoadedImageSurface()
	{
	}

	public Size DecodedPhysicalSize { get; private set; }

	public Size DecodedSize { get; private set; }

	public Size NaturalSize { get; private set; }

	public event TypedEventHandler<LoadedImageSurface, LoadedImageSourceLoadCompletedEventArgs> LoadCompleted
	{
		add
		{
			_completed += value;
			if (_pending && DispatcherQueueOrNull() == null)
				Deliver();
		}
		remove => _completed -= value;
	}

	internal event Action? PixelsChanged
	{
		add => _pixelsChanged += value;
		remove => _pixelsChanged -= value;
	}

	public static LoadedImageSurface StartLoadFromUri(Uri uri) => StartLoadFromUri(uri, default);

	public static LoadedImageSurface StartLoadFromUri(Uri uri, Size desiredMaxSize)
	{
		if (uri == null)
			throw new ArgumentNullException(nameof(uri));
		var surface = new LoadedImageSurface();
		byte[]? data = null;
		var status = LoadedImageSourceLoadStatus.Other;
		try
		{
			var path = Imaging.BitmapImage.ResolvePath(uri);
			if (File.Exists(path))
			{
				data = File.ReadAllBytes(path);
				status = LoadedImageSourceLoadStatus.Success;
			}
		}
		catch (Exception e) when (e is IOException or NotSupportedException or ArgumentException
			or UnauthorizedAccessException or UriFormatException)
		{
		}
		surface.Finish(data, status, desiredMaxSize);
		return surface;
	}

	public static LoadedImageSurface StartLoadFromStream(IRandomAccessStream stream) =>
		StartLoadFromStream(stream, default);

	public static LoadedImageSurface StartLoadFromStream(IRandomAccessStream stream, Size desiredMaxSize)
	{
		if (stream == null)
			throw new ArgumentNullException(nameof(stream));
		var surface = new LoadedImageSurface();
		byte[]? data = null;
		var status = LoadedImageSourceLoadStatus.Other;
		try
		{
			stream.Seek(0);
			using var memory = new MemoryStream();
			global::System.IO.WindowsRuntimeStreamExtensions.AsStream(stream).CopyTo(memory);
			data = memory.ToArray();
			status = LoadedImageSourceLoadStatus.Success;
		}
		catch (Exception e) when (e is IOException or NotSupportedException or ObjectDisposedException)
		{
		}
		surface.Finish(data, status, desiredMaxSize);
		return surface;
	}

	void Finish(byte[]? data, LoadedImageSourceLoadStatus status, Size desiredMaxSize)
	{
		if (data != null)
		{
			var decoded = Decode(data, desiredMaxSize);
			status = decoded ? LoadedImageSourceLoadStatus.Success : LoadedImageSourceLoadStatus.InvalidFormat;
		}
		_status = status;
		_pending = true;
		_pixelsChanged?.Invoke();
		var queue = DispatcherQueueOrNull();
		if (queue == null || !queue.TryEnqueue(Deliver))
		{
			if (_completed != null)
				Deliver();
		}
	}

	bool Decode(byte[] data, Size desiredMaxSize)
	{
		try
		{
			var image = new WpfImaging.BitmapImage();
			image.BeginInit();
			image.StreamSource = new MemoryStream(data);
			image.CacheOption = WpfImaging.BitmapCacheOption.OnLoad;
			image.EndInit();
			int w = image.PixelWidth, h = image.PixelHeight;
			if (w <= 0 || h <= 0)
				return false;
			NaturalSize = new Size(w, h);
			double scale = 1;
			if (desiredMaxSize.Width > 0 && desiredMaxSize.Height > 0)
				scale = Math.Min(1.0, Math.Min(desiredMaxSize.Width / w, desiredMaxSize.Height / h));
			int dw = Math.Max(1, (int)Math.Round(w * scale)), dh = Math.Max(1, (int)Math.Round(h * scale));
			_image = ToSurface(image, w, h, dw, dh);
			DecodedSize = DecodedPhysicalSize = new Size(dw, dh);
			return true;
		}
		catch (Exception e) when (e is IOException or NotSupportedException or ArgumentException
			or InvalidOperationException or FormatException)
		{
			return false;
		}
	}

	/// <summary>The bitmap as premultiplied Cairo pixels, scaled to the decoded size.</summary>
	internal static Cairo.ImageSurface ToSurface(WpfImaging.BitmapSource source, int w, int h, int dw, int dh)
	{
		var converted = new WpfImaging.FormatConvertedBitmap(source, WpfMedia.PixelFormats.Pbgra32, null, 0);
		var pixels = new byte[w * h * 4];
		converted.CopyPixels(pixels, w * 4, 0);
		var full = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
		full.Flush();
		for (int y = 0; y < h; y++)
			global::System.Runtime.InteropServices.Marshal.Copy(pixels, y * w * 4, full.DataPtr + y * full.Stride, w * 4);
		full.MarkDirty();
		if (dw == w && dh == h)
			return full;
		using (full)
		{
			var scaled = new Cairo.ImageSurface(Cairo.Format.Argb32, dw, dh);
			using var cr = new Cairo.Context(scaled);
			cr.Scale((double)dw / w, (double)dh / h);
			using var pattern = new Cairo.SurfacePattern(full);
			pattern.Filter = Cairo.Filter.Best;
			cr.SetSource(pattern);
			cr.Paint();
			scaled.Flush();
			return scaled;
		}
	}

	static global::Microsoft.UI.Dispatching.DispatcherQueue? DispatcherQueueOrNull() =>
		global::Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();

	void Deliver()
	{
		if (!_pending)
			return;
		_pending = false;
		_completed?.Invoke(this, new LoadedImageSourceLoadCompletedEventArgs(_status));
	}

	internal Cairo.ImageSurface? AcquireImage()
	{
		if (_image == null || _disposed)
			return null;
		_image.Flush();
		var copy = new Cairo.ImageSurface(Cairo.Format.Argb32, _image.Width, _image.Height);
		using var cr = new Cairo.Context(copy);
		cr.SetSource(_image);
		cr.Paint();
		copy.Flush();
		return copy;
	}

	public void Dispose()
	{
		_disposed = true;
		_image?.Dispose();
		_image = null;
	}
}
