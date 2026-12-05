using System;
using System.IO;
using System.Reflection;
using Windows.Foundation;
using Windows.Storage.FileProperties;

namespace Windows.Storage;

public sealed partial class StorageFile
{
	static IThumbnailEngine? _thumbnailEngine;
	static bool _thumbnailEngineLoaded;

	/// <summary>The engine that renders thumbnails; tests replace it, otherwise it is the GTK one of Gtk4.WinUI.Xaml.</summary>
	internal static IThumbnailEngine? ThumbnailEngine
	{
		get
		{
			if (!_thumbnailEngineLoaded)
			{
				_thumbnailEngineLoaded = true;
				var type = Type.GetType("Gtk4.WinUI.Platform.ThumbnailEngine, Gtk4.WinUI.Xaml", false);
				var create = type?.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
				_thumbnailEngine ??= create?.Invoke(null, null) as IThumbnailEngine;
			}
			return _thumbnailEngine;
		}
		set
		{
			_thumbnailEngine = value;
			_thumbnailEngineLoaded = value != null;
		}
	}

	/// <summary>The thumbnail at the default size of <paramref name="mode"/> (see <see cref="GetThumbnailAsync(ThumbnailMode, uint, ThumbnailOptions)"/>).</summary>
	public IAsyncOperation<StorageItemThumbnail> GetThumbnailAsync(ThumbnailMode mode) =>
		GetThumbnailAsync(mode, DefaultThumbnailSize(mode), ThumbnailOptions.None);

	public IAsyncOperation<StorageItemThumbnail> GetThumbnailAsync(ThumbnailMode mode, uint requestedSize) =>
		GetThumbnailAsync(mode, requestedSize, ThumbnailOptions.ResizeThumbnail);

	/// <summary>
	/// A PNG thumbnail whose longer edge is <paramref name="requestedSize"/> pixels at most: the picture scaled down
	/// for an image file, never enlarged, or the layer's generic file icon (<see cref="ThumbnailType.Icon"/>) for any
	/// other file. A size of 0 takes the default of the mode (190 for pictures and videos, 40 for a list, 256
	/// otherwise). <paramref name="options"/> has no effect: there is no thumbnail cache, so ReturnOnlyIfCached
	/// finds nothing cached and still renders.
	/// </summary>
	public IAsyncOperation<StorageItemThumbnail> GetThumbnailAsync(
		ThumbnailMode mode, uint requestedSize, ThumbnailOptions options)
	{
		if (mode < ThumbnailMode.PicturesView || mode > ThumbnailMode.SingleItem)
			throw new ArgumentOutOfRangeException(nameof(mode));
		var size = requestedSize == 0 ? DefaultThumbnailSize(mode) : requestedSize;
		var path = Path;
		var extension = FileType;
		return Async.Run(() =>
		{
			if (!File.Exists(path))
				throw new FileNotFoundException("The system cannot find the file specified.", path);
			var engine = ThumbnailEngine
				?? throw new NotSupportedException("No thumbnail engine is available without Gtk4.WinUI.Xaml.");
			if (engine.RenderImage(path, size) is { } image)
			{
				ImageHeader.TryReadSize(path, out var width, out var height);
				return new StorageItemThumbnail(image, ThumbnailType.Image, width, height);
			}
			return new StorageItemThumbnail(engine.RenderIcon(extension, size), ThumbnailType.Icon, size, size);
		});
	}

	static uint DefaultThumbnailSize(ThumbnailMode mode) => mode switch
	{
		ThumbnailMode.PicturesView => 190,
		ThumbnailMode.VideosView => 190,
		ThumbnailMode.ListView => 40,
		_ => 256,
	};
}
