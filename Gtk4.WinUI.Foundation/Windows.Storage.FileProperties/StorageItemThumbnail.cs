using System;
using System.IO;
using Windows.Storage.Streams;

namespace Windows.Storage.FileProperties;

/// <summary>Whether a thumbnail shows the image of a file or the icon of its type.</summary>
public enum ThumbnailType
{
	Image = 0,
	Icon = 1,
}

/// <summary>The size and kind of a thumbnail.</summary>
public interface IThumbnailProperties
{
	uint OriginalHeight { get; }

	uint OriginalWidth { get; }

	bool ReturnedSmallerCachedSize { get; }

	ThumbnailType Type { get; }
}

/// <summary>
/// A thumbnail of a file, as a PNG in a random access stream. For an image file it is the picture scaled so that its
/// longer edge is at most the requested size (never enlarged); for any other file it is the layer's generic file icon
/// and <see cref="Type"/> is <see cref="ThumbnailType.Icon"/>. <see cref="OriginalWidth"/> and
/// <see cref="OriginalHeight"/> are the pixel size of the source image (the icon size for an icon).
/// </summary>
public sealed class StorageItemThumbnail : IRandomAccessStreamWithContentType, IStreamBacked
{
	readonly IRandomAccessStreamWithContentType _stream;

	internal StorageItemThumbnail(byte[] png, ThumbnailType type, uint originalWidth, uint originalHeight)
	{
		var memory = new MemoryStream(png, 0, png.Length, writable: false);
		_stream = new StreamRandomAccessStream(memory, "image/png", () => new MemoryStream(png, 0, png.Length, false));
		Type = type;
		OriginalWidth = originalWidth;
		OriginalHeight = originalHeight;
	}

	Stream IStreamBacked.Stream => ((IStreamBacked)_stream).Stream;

	public bool CanRead => _stream.CanRead;

	public bool CanWrite => false;

	public string ContentType => _stream.ContentType;

	public uint OriginalHeight { get; }

	public uint OriginalWidth { get; }

	public ulong Position => _stream.Position;

	/// <summary>Always false: the thumbnail is made at the requested size, not taken from a cache.</summary>
	public bool ReturnedSmallerCachedSize => false;

	public ulong Size
	{
		get => _stream.Size;
		set => throw new NotSupportedException("A thumbnail cannot be resized.");
	}

	public ThumbnailType Type { get; }

	public IInputStream GetInputStreamAt(ulong position) => _stream.GetInputStreamAt(position);

	public IOutputStream GetOutputStreamAt(ulong position) =>
		throw new NotSupportedException("A thumbnail cannot be written.");

	public void Seek(ulong position) => _stream.Seek(position);

	public IRandomAccessStream CloneStream() => _stream.CloneStream();

	public void Dispose() => _stream.Dispose();
}

/// <summary>Makes the pixels of thumbnails; the GTK-side engine behind it lives in Gtk4.WinUI.Xaml.</summary>
interface IThumbnailEngine
{
	/// <summary>The image at <paramref name="path"/> scaled to fit <paramref name="size"/>, as PNG, or null when it is not an image the engine decodes.</summary>
	byte[]? RenderImage(string path, uint size);

	/// <summary>The generic file icon at <paramref name="size"/>, as PNG.</summary>
	byte[] RenderIcon(string extension, uint size);
}
