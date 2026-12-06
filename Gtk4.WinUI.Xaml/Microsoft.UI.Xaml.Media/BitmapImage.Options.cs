using System;

namespace Microsoft.UI.Xaml.Media.Imaging;

/// <summary>How a bitmap is created. The layer keeps no image cache, so every load reads and decodes its source.</summary>
[Flags]
public enum BitmapCreateOptions : uint
{
	None = 0,
	IgnoreImageCache = 8,
}

/// <summary>The unit of <see cref="BitmapImage.DecodePixelWidth"/> and <see cref="BitmapImage.DecodePixelHeight"/>.</summary>
public enum DecodePixelType
{
	Physical = 0,
	Logical = 1,
}

/// <summary>The progress of a download, in percent.</summary>
public sealed class DownloadProgressEventArgs
{
	internal DownloadProgressEventArgs(int progress)
	{
		Progress = progress;
	}

	public int Progress { get; set; }
}

public delegate void DownloadProgressEventHandler(object sender, DownloadProgressEventArgs e);

public sealed partial class BitmapImage
{
	DownloadProgressEventHandler? _downloadProgress;

	public static DependencyProperty CreateOptionsProperty { get; } = DependencyProperty.Register(
		nameof(CreateOptions), typeof(BitmapCreateOptions), typeof(BitmapImage),
		new PropertyMetadata(BitmapCreateOptions.None));

	public static DependencyProperty DecodePixelTypeProperty { get; } = DependencyProperty.Register(
		nameof(DecodePixelType), typeof(DecodePixelType), typeof(BitmapImage), new PropertyMetadata(DecodePixelType.Physical));

	/// <summary>Stored only: there is no image cache to bypass.</summary>
	public BitmapCreateOptions CreateOptions
	{
		get => (BitmapCreateOptions)GetValue(CreateOptionsProperty);
		set => SetValue(CreateOptionsProperty, value);
	}

	/// <summary>
	/// Stored only: the layer has no rasterization scale at the source, so a logical size decodes as the same number
	/// of physical pixels (the scale of a GTK window is applied when the image is drawn).
	/// </summary>
	public DecodePixelType DecodePixelType
	{
		get => (DecodePixelType)GetValue(DecodePixelTypeProperty);
		set => SetValue(DecodePixelTypeProperty, value);
	}

	/// <summary>
	/// Raised once, with 100, when the source finished loading: the layer reads local files and streams, which have
	/// no partial download to report.
	/// </summary>
	public event DownloadProgressEventHandler DownloadProgress
	{
		add
		{
			_downloadProgress += value;
			DeliverIfNoQueue();
		}
		remove => _downloadProgress -= value;
	}

	void RaiseDownloadProgress() => _downloadProgress?.Invoke(this, new DownloadProgressEventArgs(100));
}
