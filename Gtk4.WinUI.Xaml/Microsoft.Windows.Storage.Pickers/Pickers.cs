using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.Win32;
using Windows.Foundation;

namespace Microsoft.Windows.Storage.Pickers;

public enum PickerLocationId
{
	DocumentsLibrary = 0,
	ComputerFolder = 1,
	Desktop = 2,
	Downloads = 3,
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

public sealed class PickFileResult
{
	internal PickFileResult(string path)
	{
		Path = path;
	}

	public string Path { get; }
}

public sealed class PickFolderResult
{
	internal PickFolderResult(string path)
	{
		Path = path;
	}

	public string Path { get; }
}

/// <summary>Shows the system file open dialog. A cancelled dialog completes with null.</summary>
public sealed class FileOpenPicker
{
	readonly ulong _windowId;

	public FileOpenPicker(WindowId windowId)
	{
		_windowId = windowId.Value;
	}

	public string CommitButtonText { get; set; } = string.Empty;

	public IDictionary<string, IList<string>> FileTypeChoices { get; } = new Dictionary<string, IList<string>>();

	public IList<string> FileTypeFilter { get; } = new List<string>();

	public int InitialFileTypeIndex { get; set; }

	public string SettingsIdentifier { get; set; } = string.Empty;

	public string SuggestedFolder { get; set; } = string.Empty;

	public string SuggestedStartFolder { get; set; } = string.Empty;

	public PickerLocationId SuggestedStartLocation { get; set; } = PickerLocationId.Unspecified;

	public string Title { get; set; } = string.Empty;

	public PickerViewMode ViewMode { get; set; }

	public IAsyncOperation<PickFileResult> PickSingleFileAsync() => Pick(false)
		.ContinueWith(t => t.Result.FirstOrDefault()!).AsAsyncOperation();

	public IAsyncOperation<IReadOnlyList<PickFileResult>> PickMultipleFilesAsync() => Pick(true).AsAsyncOperation();

	Task<IReadOnlyList<PickFileResult>> Pick(bool multiple)
	{
		var filters = FileTypeChoices.Count > 0 ? PickerRequests.Choices(FileTypeChoices) : PickerRequests.Filter(FileTypeFilter);
		var request = new FileDialogRequest
		{
			Kind = FileDialogKind.Open,
			Title = Title,
			InitialDirectory = StartFolder(),
			Multiselect = multiple,
			Filters = filters,
			FilterIndex = Math.Max(0, Math.Min(InitialFileTypeIndex, filters.Count - 1)),
		};
		return PickerRequests.Show(request, _windowId).ContinueWith(t =>
			(IReadOnlyList<PickFileResult>)(t.Result ?? new string[0]).Select(p => new PickFileResult(p)).ToList());
	}

	string StartFolder() => !string.IsNullOrEmpty(SuggestedStartFolder) ? SuggestedStartFolder
		: !string.IsNullOrEmpty(SuggestedFolder) ? SuggestedFolder : PickerRequests.Location((int)SuggestedStartLocation);
}

/// <summary>Shows the system file save dialog. A cancelled dialog completes with null.</summary>
public sealed class FileSavePicker
{
	readonly ulong _windowId;

	public FileSavePicker(WindowId windowId)
	{
		_windowId = windowId.Value;
	}

	public string CommitButtonText { get; set; } = string.Empty;

	public string DefaultFileExtension { get; set; } = string.Empty;

	public IDictionary<string, IList<string>> FileTypeChoices { get; } = new Dictionary<string, IList<string>>();

	public int InitialFileTypeIndex { get; set; }

	public string SettingsIdentifier { get; set; } = string.Empty;

	public bool ShowOverwritePrompt { get; set; } = true;

	public string SuggestedFileName { get; set; } = string.Empty;

	public string SuggestedFolder { get; set; } = string.Empty;

	public string SuggestedStartFolder { get; set; } = string.Empty;

	public PickerLocationId SuggestedStartLocation { get; set; } = PickerLocationId.Unspecified;

	public string Title { get; set; } = string.Empty;

	public IAsyncOperation<PickFileResult> PickSaveFileAsync()
	{
		var filters = PickerRequests.Choices(FileTypeChoices);
		var folder = !string.IsNullOrEmpty(SuggestedStartFolder) ? SuggestedStartFolder
			: !string.IsNullOrEmpty(SuggestedFolder) ? SuggestedFolder
			: PickerRequests.Location((int)SuggestedStartLocation);
		var request = new FileDialogRequest
		{
			Kind = FileDialogKind.Save,
			Title = Title,
			InitialDirectory = folder,
			FileName = SuggestedFileName,
			Filters = filters,
			FilterIndex = Math.Max(0, Math.Min(InitialFileTypeIndex, filters.Count - 1)),
		};
		return PickerRequests.Show(request, _windowId).ContinueWith(t =>
			t.Result is { Length: > 0 } paths ? new PickFileResult(Complete(paths[0])) : null!).AsAsyncOperation();
	}

	string Complete(string path) =>
		DefaultFileExtension.Length > 0 && System.IO.Path.GetExtension(path).Length == 0
			? path + (DefaultFileExtension.StartsWith(".") ? DefaultFileExtension : "." + DefaultFileExtension)
			: path;
}

/// <summary>Shows the system folder dialog. A cancelled dialog completes with null.</summary>
public sealed class FolderPicker
{
	readonly ulong _windowId;

	public FolderPicker(WindowId windowId)
	{
		_windowId = windowId.Value;
	}

	public string CommitButtonText { get; set; } = string.Empty;

	public string SettingsIdentifier { get; set; } = string.Empty;

	public string SuggestedFolder { get; set; } = string.Empty;

	public string SuggestedStartFolder { get; set; } = string.Empty;

	public PickerLocationId SuggestedStartLocation { get; set; } = PickerLocationId.Unspecified;

	public string Title { get; set; } = string.Empty;

	public PickerViewMode ViewMode { get; set; }

	public IAsyncOperation<PickFolderResult> PickSingleFolderAsync() => Pick(false)
		.ContinueWith(t => t.Result.FirstOrDefault()!).AsAsyncOperation();

	public IAsyncOperation<IReadOnlyList<PickFolderResult>> PickMultipleFoldersAsync() => Pick(true).AsAsyncOperation();

	Task<IReadOnlyList<PickFolderResult>> Pick(bool multiple)
	{
		var folder = !string.IsNullOrEmpty(SuggestedStartFolder) ? SuggestedStartFolder
			: !string.IsNullOrEmpty(SuggestedFolder) ? SuggestedFolder
			: PickerRequests.Location((int)SuggestedStartLocation);
		var request = new FileDialogRequest
		{
			Kind = FileDialogKind.Folder,
			Title = Title,
			InitialDirectory = folder,
			Multiselect = multiple,
		};
		return PickerRequests.Show(request, _windowId).ContinueWith(t =>
			(IReadOnlyList<PickFolderResult>)(t.Result ?? new string[0]).Select(p => new PickFolderResult(p)).ToList());
	}
}
