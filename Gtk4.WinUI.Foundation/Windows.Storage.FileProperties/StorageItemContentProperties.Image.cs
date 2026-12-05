using System;
using System.IO;
using Windows.Foundation;

namespace Windows.Storage.FileProperties;

public sealed partial class StorageItemContentProperties
{
	/// <summary>The image properties of the file (see <see cref="ImageProperties"/> for what is read).</summary>
	public IAsyncOperation<ImageProperties> GetImagePropertiesAsync()
	{
		var path = _path;
		return Async.Run(() =>
		{
			if (!File.Exists(path))
				throw new FileNotFoundException("The system cannot find the file specified.", path);
			return new ImageProperties(path);
		});
	}

	/// <summary>The value saved for <paramref name="name"/> in this process, or the default.</summary>
	internal T? Saved<T>(string name) =>
		_saved.TryGetValue(_path, out var bag) && bag.TryGetValue(name, out var value) && value is T typed ? typed : default;
}
