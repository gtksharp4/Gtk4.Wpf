using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Streams;

namespace Windows.ApplicationModel.DataTransfer;

public sealed partial class DataPackage
{
	/// <summary>Sets the bitmap, kept as a stream reference under <see cref="StandardDataFormats.Bitmap"/>.</summary>
	public void SetBitmap(RandomAccessStreamReference value) => SetData(StandardDataFormats.Bitmap, value);

	public void SetStorageItems(IEnumerable<IStorageItem> value) => SetStorageItems(value, true);

	/// <summary>Sets the items (a snapshot of <paramref name="value"/>); <paramref name="readOnly"/> is not used.</summary>
	public void SetStorageItems(IEnumerable<IStorageItem> value, bool readOnly)
	{
		if (value == null)
			throw new global::System.ArgumentNullException(nameof(value));
		SetData(StandardDataFormats.StorageItems, (IReadOnlyList<IStorageItem>)value.ToList());
	}
}

public sealed partial class DataPackageView
{
	public IAsyncOperation<RandomAccessStreamReference> GetBitmapAsync() =>
		Result(StandardDataFormats.Bitmap, v => (RandomAccessStreamReference)v);

	public IAsyncOperation<IReadOnlyList<IStorageItem>> GetStorageItemsAsync() =>
		Result(StandardDataFormats.StorageItems, v => (IReadOnlyList<IStorageItem>)v);
}
