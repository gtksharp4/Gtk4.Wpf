using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.Win32;
using WinRT.Interop;

namespace Microsoft.UI.Xaml;

/// <summary>Turns picker settings into a dialog request and runs it, shared by both picker families.</summary>
static class PickerRequests
{
	/// <summary>Resolves a <c>PickerLocationId</c> value (same numbering in both families) to a folder, or "".</summary>
	public static string Location(int id)
	{
		string path = id switch
		{
			0 => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
			1 => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
			2 => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
			3 => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
			5 => Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
			6 => Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
			7 => Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
			_ => string.Empty,
		};
		return Directory.Exists(path) ? path : string.Empty;
	}

	/// <summary><c>FileTypeFilter</c> entries (".txt", "*") as one filter; an empty list shows every file.</summary>
	public static IReadOnlyList<FileDialogFilter> Filter(IEnumerable<string> extensions)
	{
		var patterns = extensions.Where(e => !string.IsNullOrWhiteSpace(e)).Select(Pattern).ToList();
		return patterns.Count == 0 || patterns.Contains("*")
			? new FileDialogFilter[0]
			: new[] { new FileDialogFilter(string.Join(", ", patterns), patterns) };
	}

	/// <summary><c>FileTypeChoices</c>: one filter per entry, named by the key.</summary>
	public static IReadOnlyList<FileDialogFilter> Choices(IDictionary<string, IList<string>> choices) =>
		choices.Select(c => new FileDialogFilter(c.Key, c.Value.Select(Pattern).ToList())).ToList();

	public static async Task<string[]?> Show(FileDialogRequest request, object picker)
	{
		var handle = InitializeWithWindow.HandleOf(picker);
		var resolver = PlatformServices.WindowResolver;
		return await UiThread.Run(() =>
		{
			request.Owner = handle == IntPtr.Zero ? null : resolver((ulong)(long)handle);
			return PlatformServices.FileDialogs.Show(request);
		});
	}

	public static Task<string[]?> Show(FileDialogRequest request, ulong windowId)
	{
		var resolver = PlatformServices.WindowResolver;
		return UiThread.Run(() =>
		{
			request.Owner = windowId == 0 ? null : resolver(windowId);
			return PlatformServices.FileDialogs.Show(request);
		});
	}

	static string Pattern(string extension)
	{
		extension = extension.Trim();
		return extension == "*" ? "*" : extension.StartsWith(".") ? "*" + extension : "*." + extension;
	}
}
