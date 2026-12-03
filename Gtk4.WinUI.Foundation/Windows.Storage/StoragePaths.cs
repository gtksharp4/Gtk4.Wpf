using System;
using System.IO;

namespace Windows.Storage;

/// <summary>Path rules shared by the storage types: absolute paths, <c>ms-appx</c> and <c>ms-appdata</c> URIs.</summary>
static class StoragePaths
{
	/// <summary>Windows and macOS file systems are case-insensitive by default; Linux is not.</summary>
	public static readonly StringComparison PathComparison =
		global::System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(global::System.Runtime.InteropServices.OSPlatform.Linux)
			? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

	public static readonly StringComparer PathComparer =
		PathComparison == StringComparison.Ordinal ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

	/// <summary>Resolves a path or an <c>ms-appx:///</c> / <c>ms-appdata:///</c> URI to a file system path.</summary>
	public static string Resolve(string pathOrUri)
	{
		if (pathOrUri == null) throw new ArgumentNullException(nameof(pathOrUri));
		if (pathOrUri.StartsWith("ms-appx:", StringComparison.OrdinalIgnoreCase)
			|| pathOrUri.StartsWith("ms-appdata:", StringComparison.OrdinalIgnoreCase))
			return ResolveUri(new Uri(pathOrUri));
		return RequireAbsolute(pathOrUri);
	}

	public static string ResolveUri(Uri uri)
	{
		if (uri == null) throw new ArgumentNullException(nameof(uri));
		var local = Uri.UnescapeDataString(uri.AbsolutePath).TrimStart('/');
		if (uri.Scheme.Equals("ms-appx", StringComparison.OrdinalIgnoreCase))
			return Combine(AppContext.BaseDirectory, local);
		if (!uri.Scheme.Equals("ms-appdata", StringComparison.OrdinalIgnoreCase))
			throw new ArgumentException("Only ms-appx and ms-appdata URIs name application files.", nameof(uri));
		var slash = local.IndexOf('/');
		var area = (slash < 0 ? local : local.Substring(0, slash)).ToLowerInvariant();
		var rest = slash < 0 ? "" : local.Substring(slash + 1);
		var data = ApplicationData.Current;
		var root = area switch
		{
			"local" => data.LocalFolder.Path,
			"roaming" => data.RoamingFolder.Path,
			"temp" => data.TemporaryFolder.Path,
			"localcache" => data.LocalCacheFolder.Path,
			_ => throw new ArgumentException("Unknown ms-appdata location: " + area, nameof(uri)),
		};
		return Combine(root, rest);
	}

	public static string RequireAbsolute(string path)
	{
		if (path == null) throw new ArgumentNullException(nameof(path));
		if (path.Length == 0 || !Path.IsPathRooted(path))
			throw new ArgumentException("The path must be absolute.", nameof(path));
		return Path.GetFullPath(path);
	}

	/// <summary>Combines a root with a relative path that may name sub folders but never leaves the root.</summary>
	public static string Combine(string root, string relative)
	{
		if (relative == null) throw new ArgumentNullException(nameof(relative));
		if (relative.Length == 0 || Path.IsPathRooted(relative) || relative.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
			throw new ArgumentException("The name is not a valid relative path.", nameof(relative));
		var full = Path.GetFullPath(Path.Combine(root, relative));
		var prefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
			+ Path.DirectorySeparatorChar;
		if (!full.StartsWith(prefix, PathComparison))
			throw new ArgumentException("The path leaves its folder.", nameof(relative));
		return full;
	}

	/// <summary>A single name, no separators.</summary>
	public static string RequireName(string name)
	{
		if (string.IsNullOrEmpty(name))
			throw new ArgumentException("The name is empty.", nameof(name));
		if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
			throw new ArgumentException("The name contains invalid characters.", nameof(name));
		return name;
	}

	/// <summary>"name (2).ext", "name (3).ext", ... the first that does not exist.</summary>
	public static string UniquePath(string directory, string name)
	{
		var stem = Path.GetFileNameWithoutExtension(name);
		var extension = Path.GetExtension(name);
		for (int i = 2; ; i++)
		{
			var candidate = Path.Combine(directory, $"{stem} ({i}){extension}");
			if (!File.Exists(candidate) && !Directory.Exists(candidate))
				return candidate;
		}
	}

	public static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);
}
