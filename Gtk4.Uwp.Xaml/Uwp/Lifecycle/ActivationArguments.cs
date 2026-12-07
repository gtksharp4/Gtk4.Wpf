using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Windows.ApplicationModel;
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
	public static ActivationKind Classify(string[] command, out Uri? uri, out IReadOnlyList<IStorageItem>? files) =>
		Classify(command, null, out uri, out files);

	/// <summary>
	/// As above, but with a manifest only what it declares is an activation: a scheme of a
	/// <c>uap:Protocol</c> extension, and files whose extensions are all declared as file types (or <c>.*</c>);
	/// anything else is a launch, as UWP would never have routed it to the app.
	/// </summary>
	public static ActivationKind Classify(string[] command, AppManifest? manifest, out Uri? uri,
		out IReadOnlyList<IStorageItem>? files)
	{
		uri = null;
		files = null;
		if (command.Length == 0)
			return ActivationKind.Launch;
		if (Array.TrueForAll(command, File.Exists))
		{
			if (manifest != null && !Array.TrueForAll(command, c => DeclaresFileType(manifest, c)))
				return ActivationKind.Launch;
			var items = new List<IStorageItem>(command.Length);
			foreach (var path in command)
				items.Add(StorageFile.GetFileFromPathAsync(Path.GetFullPath(path)).AsTask().GetAwaiter().GetResult());
			files = items;
			return ActivationKind.File;
		}
		if (command.Length == 1 && Uri.TryCreate(command[0], UriKind.Absolute, out var parsed)
			&& parsed.Scheme.Length > 1 && !parsed.IsFile
			&& (manifest == null || manifest.ProtocolSchemes.Contains(parsed.Scheme.ToLowerInvariant())))
		{
			uri = parsed;
			return ActivationKind.Protocol;
		}
		return ActivationKind.Launch;
	}

	static bool DeclaresFileType(AppManifest manifest, string path) =>
		manifest.FileTypes.Contains(".*") || manifest.FileTypes.Contains(Path.GetExtension(path).ToLowerInvariant());
}
