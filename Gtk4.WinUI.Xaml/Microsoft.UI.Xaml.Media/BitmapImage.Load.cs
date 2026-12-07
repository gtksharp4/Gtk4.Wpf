using System;
using System.IO;
using WpfMedia = System.Windows.Media;
using WpfImaging = System.Windows.Media.Imaging;

namespace Microsoft.UI.Xaml.Media.Imaging;

public partial class BitmapSource
{
	int _pixelHeight;

	int _pixelWidth;

	public int PixelHeight
	{
		get => _pixelHeight;
		internal set
		{
			int old = _pixelHeight;
			_pixelHeight = value;
			RaiseComputedChanged(PixelHeightProperty, old, value);
		}
	}

	public int PixelWidth
	{
		get => _pixelWidth;
		internal set
		{
			int old = _pixelWidth;
			_pixelWidth = value;
			RaiseComputedChanged(PixelWidthProperty, old, value);
		}
	}
}

public sealed partial class BitmapImage
{
	RoutedEventHandler? _opened;
	ExceptionRoutedEventHandler? _failed;
	WpfMedia.ImageSource? _peer;
	bool _pending;
	bool _progressPending;
	string? _error;

	public static DependencyProperty DecodePixelHeightProperty { get; } = DependencyProperty.Register(
		nameof(DecodePixelHeight), typeof(int), typeof(BitmapImage), new PropertyMetadata(0));

	public static DependencyProperty DecodePixelWidthProperty { get; } = DependencyProperty.Register(
		nameof(DecodePixelWidth), typeof(int), typeof(BitmapImage), new PropertyMetadata(0));

	public int DecodePixelHeight
	{
		get => (int)GetValue(DecodePixelHeightProperty);
		set => SetValue(DecodePixelHeightProperty, value);
	}

	public int DecodePixelWidth
	{
		get => (int)GetValue(DecodePixelWidthProperty);
		set => SetValue(DecodePixelWidthProperty, value);
	}

	public event RoutedEventHandler ImageOpened
	{
		add
		{
			_opened += value;
			DeliverIfNoQueue();
		}
		remove => _opened -= value;
	}

	public event ExceptionRoutedEventHandler ImageFailed
	{
		add
		{
			_failed += value;
			DeliverIfNoQueue();
		}
		remove => _failed -= value;
	}

	// WinUI loads asynchronously: the result is delivered through the dispatcher queue, so a handler added right
	// after the URI was set still hears it. Without a queue (before Application.Start) it is delivered as soon as a
	// handler for it exists.
	void Complete(string? error)
	{
		if (error == null)
			_progressPending = true;
		_pending = true;
		_error = error;
		var queue = DispatcherQueue;
		if (queue != null && queue.TryEnqueue(Deliver))
			return;
		Deliver();
	}

	void DeliverIfNoQueue()
	{
		if ((_pending || _progressPending) && DispatcherQueue == null)
			Deliver();
	}

	void Deliver()
	{
		if (_progressPending && _downloadProgress != null)
		{
			_progressPending = false;
			RaiseDownloadProgress();
		}
		if (!_pending)
			return;
		if (_error == null)
		{
			if (_opened == null) return;
			_pending = false;
			_opened(this, new RoutedEventArgs { OriginalSource = this });
		}
		else
		{
			if (_failed == null) return;
			_pending = false;
			_failed(this, new ExceptionRoutedEventArgs(_error));
		}
	}

	internal override WpfMedia.ImageSource? PeerSource => _peer;

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == UriSourceProperty || dp == DecodePixelHeightProperty || dp == DecodePixelWidthProperty)
			Load();
	}

	void Load()
	{
		var uri = UriSource;
		_progressPending = false;
		ResetAnimation();
		_peer = null;
		PixelWidth = PixelHeight = 0;
		if (uri == null)
		{
			RaisePeerSourceChanged();
			return;
		}
		string? error = null;
		try
		{
			var path = ResolvePath(uri);
			if (!File.Exists(path))
				throw new FileNotFoundException("The image file was not found: " + path);
			var image = new WpfImaging.BitmapImage();
			image.BeginInit();
			image.UriSource = new Uri(path);
			image.CacheOption = WpfImaging.BitmapCacheOption.OnLoad;
			if (DecodePixelWidth > 0) image.DecodePixelWidth = DecodePixelWidth;
			if (DecodePixelHeight > 0) image.DecodePixelHeight = DecodePixelHeight;
			image.EndInit();
			_peer = image;
			PixelWidth = image.PixelWidth;
			PixelHeight = image.PixelHeight;
			DetectAnimation(path);
		}
		catch (Exception e) when (e is IOException or NotSupportedException or ArgumentException
			or InvalidOperationException or UriFormatException)
		{
			error = e.Message;
		}
		RaisePeerSourceChanged();
		Complete(error);
	}

	/// <summary>The file a ms-appx:///, relative or file URI names; the app directory is the package root.</summary>
	internal static string ResolvePath(Uri uri)
	{
		if (!uri.IsAbsoluteUri)
			return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, uri.OriginalString.TrimStart('/', '\\')));
		if (uri.Scheme == "ms-appx")
			return Path.GetFullPath(Path.Combine(
				AppContext.BaseDirectory, Uri.UnescapeDataString(uri.AbsolutePath).TrimStart('/', '\\')));
		if (uri.IsFile)
			return uri.LocalPath;
		throw new NotSupportedException("The image URI scheme '" + uri.Scheme + "' is not supported.");
	}
}
