using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.Win32;
using Windows.Foundation;

namespace Windows.Storage.Pickers;

public enum PickerLocationId
{
	DocumentsLibrary = 0,
	ComputerFolder = 1,
	Desktop = 2,
	Downloads = 3,
	HomeGroup = 4,
	MusicLibrary = 5,
	PicturesLibrary = 6,
	VideosLibrary = 7,
	Objects3D = 8,
	Unspecified = 9,
}

public enum PickerViewMode
{
	List = 0,
	Thumbnail = 1,
}

/// <summary>
/// The Windows.Storage picker shapes. As in WinUI 3 the owner window is given through
/// <c>WinRT.Interop.InitializeWithWindow.Initialize</c>; a cancelled dialog completes with null.
/// </summary>
public sealed class FileOpenPicker
{
	public FileOpenPicker()
	{
	}

	public string CommitButtonText { get; set; } = string.Empty;

	public IList<string> FileTypeFilter { get; } = new List<string>();

	public string SettingsIdentifier { get; set; } = string.Empty;

	public PickerLocationId SuggestedStartLocation { get; set; } = PickerLocationId.Unspecified;

	public PickerViewMode ViewMode { get; set; }

	public IAsyncOperation<StorageFile> PickSingleFileAsync() => Pick(false)
		.ContinueWith(t => t.Result.FirstOrDefault()!).AsAsyncOperation();

	public IAsyncOperation<IReadOnlyList<StorageFile>> PickMultipleFilesAsync() => Pick(true).AsAsyncOperation();

	Task<IReadOnlyList<StorageFile>> Pick(bool multiple)
	{
		var request = new FileDialogRequest
		{
			Kind = FileDialogKind.Open,
			InitialDirectory = PickerRequests.Location((int)SuggestedStartLocation),
			Multiselect = multiple,
			Filters = PickerRequests.Filter(FileTypeFilter),
		};
		return PickerRequests.Show(request, this).ContinueWith(t =>
			(IReadOnlyList<StorageFile>)(t.Result ?? new string[0]).Select(p => new StorageFile(p)).ToList());
	}
}

public sealed class FileSavePicker
{
	public FileSavePicker()
	{
	}

	public string CommitButtonText { get; set; } = string.Empty;

	public string DefaultFileExtension { get; set; } = string.Empty;

	public IDictionary<string, IList<string>> FileTypeChoices { get; } = new Dictionary<string, IList<string>>();

	public string SettingsIdentifier { get; set; } = string.Empty;

	public string SuggestedFileName { get; set; } = string.Empty;

	public PickerLocationId SuggestedStartLocation { get; set; } = PickerLocationId.Unspecified;

	/// <summary>Completes with the chosen file, created empty when it does not exist yet, as in Windows.</summary>
	public IAsyncOperation<StorageFile> PickSaveFileAsync()
	{
		var request = new FileDialogRequest
		{
			Kind = FileDialogKind.Save,
			InitialDirectory = PickerRequests.Location((int)SuggestedStartLocation),
			FileName = SuggestedFileName,
			Filters = PickerRequests.Choices(FileTypeChoices),
		};
		return PickerRequests.Show(request, this).ContinueWith(t =>
		{
			if (t.Result is not { Length: > 0 } paths)
				return null!;
			var path = Complete(paths[0]);
			if (!File.Exists(path))
				using (File.Create(path))
				{
				}
			return new StorageFile(path);
		}).AsAsyncOperation();
	}

	string Complete(string path) =>
		DefaultFileExtension.Length > 0 && Path.GetExtension(path).Length == 0
			? path + (DefaultFileExtension.StartsWith(".") ? DefaultFileExtension : "." + DefaultFileExtension)
			: path;
}

public sealed class FolderPicker
{
	public FolderPicker()
	{
	}

	public string CommitButtonText { get; set; } = string.Empty;

	public IList<string> FileTypeFilter { get; } = new List<string>();

	public string SettingsIdentifier { get; set; } = string.Empty;

	public PickerLocationId SuggestedStartLocation { get; set; } = PickerLocationId.Unspecified;

	public PickerViewMode ViewMode { get; set; }

	public IAsyncOperation<StorageFolder> PickSingleFolderAsync()
	{
		var request = new FileDialogRequest
		{
			Kind = FileDialogKind.Folder,
			InitialDirectory = PickerRequests.Location((int)SuggestedStartLocation),
		};
		return PickerRequests.Show(request, this).ContinueWith(t =>
			t.Result is { Length: > 0 } paths ? new StorageFolder(paths[0]) : null!).AsAsyncOperation();
	}
}
