using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;

namespace Windows.Storage.FileProperties;

/// <summary>How the camera was held; the values of the EXIF orientation tag.</summary>
public enum PhotoOrientation
{
	Unspecified = 0,
	Normal = 1,
	FlipHorizontal = 2,
	Rotate180 = 3,
	FlipVertical = 4,
	Transpose = 5,
	Rotate270 = 6,
	Transverse = 7,
	Rotate90 = 8,
}

/// <summary>
/// The image properties of a file. <see cref="Width"/> and <see cref="Height"/> are read from the header of a PNG,
/// JPEG, GIF or BMP file (0 for any other file). <see cref="Title"/>, <see cref="Rating"/>, <see cref="Keywords"/>
/// and <see cref="DateTaken"/> behave as the other saved properties of the layer: they are kept in this process
/// until <see cref="SavePropertiesAsync()"/>, which makes them what every later <c>ImageProperties</c> of the same
/// path reads, and are not written into the file (no EXIF or XMP writer is available). The camera, the GPS position,
/// the people and the EXIF <see cref="Orientation"/> are not read from the file: the camera strings are empty, the
/// position is null, the people are none and the orientation is <see cref="PhotoOrientation.Normal"/>.
/// <see cref="DateTaken"/> is 1601-01-01 until it is set.
/// </summary>
public sealed class ImageProperties : IStorageItemExtraProperties
{
	internal const string TitleKey = "System.Title";
	internal const string RatingKey = "System.Rating";
	internal const string KeywordsKey = "System.Keywords";
	internal const string DateTakenKey = "System.Photo.DateTaken";

	static readonly DateTimeOffset _unset = new DateTimeOffset(1601, 1, 1, 0, 0, 0, TimeSpan.Zero);

	readonly StorageItemContentProperties _store;
	readonly List<string> _keywords;

	internal ImageProperties(string path)
	{
		_store = new StorageItemContentProperties(path);
		ImageHeader.TryReadSize(path, out var width, out var height);
		Width = width;
		Height = height;
		Title = _store.Saved<string>(TitleKey) ?? string.Empty;
		Rating = _store.Saved<uint?>(RatingKey) ?? 0;
		DateTaken = _store.Saved<DateTimeOffset?>(DateTakenKey) ?? _unset;
		_keywords = new List<string>(_store.Saved<string[]>(KeywordsKey) ?? Array.Empty<string>());
	}

	public string CameraManufacturer { get; set; } = string.Empty;

	public string CameraModel { get; set; } = string.Empty;

	public DateTimeOffset DateTaken { get; set; }

	public uint Height { get; }

	public IList<string> Keywords => _keywords;

	public double? Latitude => null;

	public double? Longitude => null;

	public PhotoOrientation Orientation => PhotoOrientation.Normal;

	public IReadOnlyList<string> PeopleNames { get; } = Array.Empty<string>();

	/// <summary>A rating from 0 to 99; it is checked against that range when it is saved.</summary>
	public uint Rating { get; set; }

	public string Title { get; set; }

	public uint Width { get; }

	public IAsyncOperation<IDictionary<string, object>> RetrievePropertiesAsync(IEnumerable<string> propertiesToRetrieve) =>
		_store.RetrievePropertiesAsync(propertiesToRetrieve);

	public IAsyncAction SavePropertiesAsync(IEnumerable<KeyValuePair<string, object>> propertiesToSave) =>
		_store.SavePropertiesAsync(propertiesToSave);

	/// <summary>Saves <see cref="Title"/>, <see cref="Rating"/>, <see cref="Keywords"/> and <see cref="DateTaken"/>.</summary>
	public IAsyncAction SavePropertiesAsync()
	{
		if (Rating > 99)
			throw new ArgumentOutOfRangeException(nameof(Rating), "A rating is from 0 to 99.");
		var values = new List<KeyValuePair<string, object>>
		{
			new KeyValuePair<string, object>(TitleKey, Title ?? string.Empty),
			new KeyValuePair<string, object>(RatingKey, (uint?)Rating),
			new KeyValuePair<string, object>(KeywordsKey, _keywords.ToArray()),
			new KeyValuePair<string, object>(DateTakenKey, (DateTimeOffset?)DateTaken),
		};
		return _store.SavePropertiesAsync(values);
	}
}
