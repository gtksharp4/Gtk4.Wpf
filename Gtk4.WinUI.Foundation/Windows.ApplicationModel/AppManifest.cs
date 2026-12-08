using System;
using System.Collections.Generic;
using System.IO;
using IoDirectory = System.IO.Directory;
using System.Linq;
using System.Xml.Linq;

namespace Windows.ApplicationModel;

/// <summary>
/// The parts of a <c>Package.appxmanifest</c> (or <c>AppxManifest.xml</c>) this layer uses: the identity, the
/// display names, the logos and the description. Values that are resource references (<c>ms-resource:</c>) or build
/// placeholders (<c>$...$</c>) are treated as absent. A missing or unreadable manifest is no manifest.
/// </summary>
sealed class AppManifest
{
	static readonly string[] FileNames = { "Package.appxmanifest", "AppxManifest.xml" };

	public string? IdentityName { get; private set; }

	public string? IdentityPublisher { get; private set; }

	public Version? IdentityVersion { get; private set; }

	public string? DisplayName { get; private set; }

	public string? PublisherDisplayName { get; private set; }

	public string? Description { get; private set; }

	/// <summary>Package logo (<c>Properties/Logo</c>), relative to the package root.</summary>
	public string? Logo { get; private set; }

	/// <summary>Application logo (<c>Square44x44Logo</c>), the one used for the window icon.</summary>
	public string? Square44x44Logo { get; private set; }

	/// <summary>The protocol schemes the app declares (<c>uap:Protocol Name</c>), lower case.</summary>
	public IReadOnlyList<string> ProtocolSchemes { get; private set; } = Array.Empty<string>();

	/// <summary>The file extensions the app declares (<c>uap:FileType</c>), lower case with the dot; <c>.*</c> is any.</summary>
	public IReadOnlyList<string> FileTypes { get; private set; } = Array.Empty<string>();

	/// <summary>The directory the manifest was read from.</summary>
	public string Root { get; private set; } = string.Empty;

	public static AppManifest? Load(string directory)
	{
		try
		{
			foreach (var name in FileNames)
			{
				var path = Path.Combine(directory, name);
				if (File.Exists(path))
					return Parse(XDocument.Load(path), directory);
			}
		}
		catch (Exception)
		{
			// Unreadable or malformed: behave as if the app had no manifest.
		}
		return null;
	}

	internal static AppManifest? Parse(XDocument document, string directory)
	{
		var root = document.Root;
		if (root == null || root.Name.LocalName != "Package")
			return null;
		var identity = Child(root, "Identity");
		var properties = Child(root, "Properties");
		var visual = root.Descendants().FirstOrDefault(e => e.Name.LocalName == "VisualElements");
		Version? version = null;
		if (Text(identity?.Attribute("Version")?.Value) is { } v && Version.TryParse(v, out var parsed))
			version = parsed;
		return new AppManifest
		{
			Root = directory,
			IdentityName = Text(identity?.Attribute("Name")?.Value),
			IdentityPublisher = Text(identity?.Attribute("Publisher")?.Value),
			IdentityVersion = version,
			DisplayName = Text(Child(properties, "DisplayName")?.Value) ?? Text(visual?.Attribute("DisplayName")?.Value),
			PublisherDisplayName = Text(Child(properties, "PublisherDisplayName")?.Value),
			Description = Text(visual?.Attribute("Description")?.Value),
			Logo = Text(Child(properties, "Logo")?.Value),
			Square44x44Logo = Text(visual?.Attribute("Square44x44Logo")?.Value),
			ProtocolSchemes = root.Descendants().Where(e => e.Name.LocalName == "Protocol")
				.Select(e => e.Attribute("Name")?.Value?.Trim().ToLowerInvariant())
				.Where(n => !string.IsNullOrEmpty(n)).Select(n => n!).Distinct().ToArray(),
			FileTypes = root.Descendants().Where(e => e.Name.LocalName == "FileType")
				.Select(e => e.Value.Trim().ToLowerInvariant()).Where(t => t.Length > 0)
				.Select(t => t[0] == '.' ? t : "." + t).Distinct().ToArray(),
		};
	}

	/// <summary>
	/// The file of a manifest logo path: the path itself, else the best scaled variant next to it
	/// (<c>Name.scale-200.png</c>, then <c>Name.targetsize-N.png</c>), else null.
	/// </summary>
	public string? ResolveAsset(string? relative)
	{
		if (string.IsNullOrEmpty(relative))
			return null;
		var path = Path.Combine(Root, relative!.Replace('\\', Path.DirectorySeparatorChar));
		if (File.Exists(path))
			return path;
		var folder = Path.GetDirectoryName(path);
		if (folder == null || !IoDirectory.Exists(folder))
			return null;
		var stem = Path.GetFileNameWithoutExtension(path);
		var extension = Path.GetExtension(path);
		var candidates = IoDirectory.GetFiles(folder, stem + ".*" + extension)
			.Where(f => !f.Contains("altform-")).ToArray();
		return candidates.OrderBy(f => Rank(Path.GetFileName(f))).FirstOrDefault();
	}

	static int Rank(string file)
	{
		// Prefer scale-200 (the template's), then other scales close to it, then target sizes.
		var scale = Number(file, "scale-");
		if (scale > 0)
			return Math.Abs(scale - 200);
		var target = Number(file, "targetsize-");
		return target > 0 ? 1000 + Math.Abs(target - 32) : 5000;
	}

	static int Number(string file, string key)
	{
		var i = file.IndexOf(key, StringComparison.OrdinalIgnoreCase);
		if (i < 0)
			return 0;
		i += key.Length;
		int j = i;
		while (j < file.Length && char.IsDigit(file[j]))
			j++;
		return int.TryParse(file.Substring(i, j - i), out var n) ? n : 0;
	}

	static XElement? Child(XElement? parent, string name) =>
		parent?.Elements().FirstOrDefault(e => e.Name.LocalName == name);

	static string? Text(string? value)
	{
		var v = value?.Trim();
		if (string.IsNullOrEmpty(v) || v!.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase)
			|| v.IndexOf('$') >= 0)
			return null;
		return v;
	}
}
