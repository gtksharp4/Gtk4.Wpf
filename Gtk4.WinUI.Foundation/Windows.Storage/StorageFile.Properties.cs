using System;
using System.IO;

namespace Windows.Storage;

public sealed partial class StorageFile
{
	/// <summary>The type as the shell names it, "TXT File" for a ".txt" file; "File" without an extension.</summary>
	public string DisplayType
	{
		get
		{
			var ext = FileType.TrimStart('.');
			return ext.Length == 0 ? "File" : ext.ToUpperInvariant() + " File";
		}
	}

	public StorageProvider Provider => StorageProvider.Local;

	/// <summary>The system and saved properties of the file; the typed music, video, image and document sets are not provided.</summary>
	public FileProperties.StorageItemContentProperties Properties => new FileProperties.StorageItemContentProperties(Path);
}
