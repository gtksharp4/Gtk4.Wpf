using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;

namespace Windows.ApplicationModel.Resources;

/// <summary>
/// Reads <c>.resw</c> files from the application directory: <c>Strings/{language}/{map}.resw</c> for the UI culture
/// (then its parents, <c>en-US</c>, <c>en</c> and any other language folder), or <c>{map}.resw</c> next to the executable.
/// </summary>
static partial class ResourceStore
{
	static readonly Dictionary<string, Dictionary<string, string>?> _cache =
		new Dictionary<string, Dictionary<string, string>?>(StringComparer.OrdinalIgnoreCase);

	public static string DefaultMap => "Resources";

	public static string Get(string map, string name)
	{
		if (string.IsNullOrEmpty(name))
			return string.Empty;
		if (TryCustom(name, out string custom))
			return custom;
		var entries = Load(string.IsNullOrEmpty(map) ? DefaultMap : map);
		if (entries == null)
			return string.Empty;
		// A reference such as "Hello/Content" names the entry "Hello.Content".
		return entries.TryGetValue(name.Replace('/', '.'), out var value) ? value : string.Empty;
	}

	static Dictionary<string, string>? Load(string map)
	{
		string baseDirectory = AppContext.BaseDirectory;
		string key = baseDirectory + "|" + CultureInfo.CurrentUICulture.Name + "|"
			+ global::Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride + "|" + map;
		lock (_cache)
		{
			if (_cache.TryGetValue(key, out var cached))
				return cached;
			var entries = Read(FindFile(baseDirectory, map));
			_cache[key] = entries;
			return entries;
		}
	}

	static string? FindFile(string baseDirectory, string map)
	{
		string strings = Path.Combine(baseDirectory, "Strings");
		var languages = new List<string>();
		string languageOverride = global::Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride;
		if (languageOverride.Length > 0)
		{
			try
			{
				for (var culture = CultureInfo.GetCultureInfo(languageOverride); !string.IsNullOrEmpty(culture.Name);
					culture = culture.Parent)
					languages.Add(culture.Name);
			}
			catch (CultureNotFoundException)
			{
				languages.Add(languageOverride);
			}
		}
		for (var culture = CultureInfo.CurrentUICulture; !string.IsNullOrEmpty(culture.Name); culture = culture.Parent)
			languages.Add(culture.Name);
		languages.Add("en-US");
		languages.Add("en");
		if (Directory.Exists(strings))
		{
			// On a case-sensitive file system "en-US" and "en-us" are two folders: every variant is a candidate.
			var folders = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
			var ordered = new List<string>(Directory.GetDirectories(strings));
			ordered.Sort(StringComparer.OrdinalIgnoreCase);
			foreach (string directory in ordered)
			{
				string name = Path.GetFileName(directory);
				if (!folders.TryGetValue(name, out var variants))
					folders[name] = variants = new List<string>();
				variants.Add(directory);
			}
			foreach (string language in languages)
			{
				if (!folders.TryGetValue(language, out var variants))
					continue;
				foreach (string folder in variants)
				{
					string path = Path.Combine(folder, map + ".resw");
					if (File.Exists(path))
						return path;
				}
			}
			foreach (string directory in ordered)
			{
				string path = Path.Combine(directory, map + ".resw");
				if (File.Exists(path))
					return path;
			}
		}
		string direct = Path.Combine(baseDirectory, map + ".resw");
		return File.Exists(direct) ? direct : null;
	}

	static Dictionary<string, string>? Read(string? path)
	{
		if (path == null)
			return null;
		var entries = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (var data in XDocument.Load(path).Root!.Elements("data"))
		{
			string? name = (string?)data.Attribute("name");
			if (name != null)
				entries[name] = (string?)data.Element("value") ?? string.Empty;
		}
		return entries;
	}
}
