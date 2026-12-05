using System.IO;
using Windows.Storage;

namespace Windows.Storage.Pickers;

public sealed partial class FileSavePicker
{
	/// <summary>
	/// A file whose name and folder the dialog starts with; it takes the place of <see cref="SuggestedFileName"/> and
	/// of the folder of <see cref="SuggestedStartLocation"/>. The file is only a suggestion: the picker returns the
	/// file the user chooses, created empty when it does not exist.
	/// </summary>
	public StorageFile SuggestedSaveFile { get; set; } = null!;

	string SuggestedName => SuggestedSaveFile != null ? SuggestedSaveFile.Name : SuggestedFileName;

	string SuggestedDirectory =>
		SuggestedSaveFile != null && Path.GetDirectoryName(SuggestedSaveFile.Path) is { Length: > 0 } directory
			&& Directory.Exists(directory)
			? directory
			: Microsoft.UI.Xaml.PickerRequests.Location((int)SuggestedStartLocation);
}
