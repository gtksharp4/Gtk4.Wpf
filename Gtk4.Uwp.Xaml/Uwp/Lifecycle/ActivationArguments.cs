using System;
using System.Collections.Generic;
using System.IO;
using Windows.ApplicationModel.Activation;
using Windows.Storage;

namespace Windows.UI.Xaml;

/// <summary>Reads how the app was started from its command line.</summary>
static class ActivationArguments
{
	/// <summary>
	/// A lone argument that is a URI with a scheme of its own (not a path, not <c>file</c>) is a protocol activation;
	/// arguments that all name existing files are a file activation; anything else, a launch.
	/// </summary>
	public static ActivationKind Classify(string[] command, out Uri? uri, out IReadOnlyList<IStorageItem>? files)
	{
		uri = null;
		files = null;
		if (command.Length == 0)
			return ActivationKind.Launch;
		if (Array.TrueForAll(command, File.Exists))
		{
			var items = new List<IStorageItem>(command.Length);
			foreach (var path in command)
				items.Add(StorageFile.GetFileFromPathAsync(Path.GetFullPath(path)).AsTask().GetAwaiter().GetResult());
			files = items;
			return ActivationKind.File;
		}
		if (command.Length == 1 && Uri.TryCreate(command[0], UriKind.Absolute, out var parsed)
			&& parsed.Scheme.Length > 1 && !parsed.IsFile)
		{
			uri = parsed;
			return ActivationKind.Protocol;
		}
		return ActivationKind.Launch;
	}
}
