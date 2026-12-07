using System;
using System.IO;

namespace Windows.Storage;

/// <summary>The user's library folders, mapped to the platform's well-known directories.</summary>
public static class KnownFolders
{
	public static StorageFolder DocumentsLibrary => Folder(Environment.SpecialFolder.MyDocuments);

	public static StorageFolder PicturesLibrary => Folder(Environment.SpecialFolder.MyPictures);

	public static StorageFolder MusicLibrary => Folder(Environment.SpecialFolder.MyMusic);

	public static StorageFolder VideosLibrary => Folder(Environment.SpecialFolder.MyVideos);

	internal static StorageFolder Folder(Environment.SpecialFolder folder)
	{
		var path = Environment.GetFolderPath(folder);
		if (string.IsNullOrEmpty(path))
		{
			// Linux without the XDG user directory configured: fall back to a folder under the home directory.
			path = Path.Combine(
				Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), folder.ToString().Replace("My", ""));
			Directory.CreateDirectory(path);
		}
		return new StorageFolder(path);
	}
}
