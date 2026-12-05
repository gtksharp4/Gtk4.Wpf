using System;

namespace Windows.Storage.FileProperties;

[Flags]
public enum PropertyPrefetchOptions : uint
{
	None = 0,
	MusicProperties = 1,
	VideoProperties = 2,
	ImageProperties = 4,
	DocumentProperties = 8,
	BasicProperties = 16,
}

[Flags]
public enum ThumbnailOptions : uint
{
	None = 0,
	ReturnOnlyIfCached = 1,
	ResizeThumbnail = 2,
	UseCurrentScale = 4,
}
