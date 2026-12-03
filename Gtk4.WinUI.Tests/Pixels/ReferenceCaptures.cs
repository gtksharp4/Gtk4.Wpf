using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Gtk4.WinUI.Tests.Pixels;

/// <summary>A control's bounds from the capture's UI Automation evidence, in client pixels.</summary>
sealed record ControlBounds(string Id, string Type, int X, int Y, int Width, int Height);

/// <summary>The reference captures of real WinUI 3 under docs/winui/reference/controls.</summary>
static class ReferenceCaptures
{
	static string? _directory;

	public static string Directory => _directory ??= Locate();

	static string Locate()
	{
		for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
		{
			var candidate = Path.Combine(dir.FullName, "docs", "winui", "reference", "controls");
			if (System.IO.Directory.Exists(candidate))
			{
				return candidate;
			}
		}

		throw new DirectoryNotFoundException("docs/winui/reference/controls was not found above " + AppContext.BaseDirectory);
	}

	public static string Key(string page, string theme) => page + "-" + theme.ToLowerInvariant();

	public static string ImagePath(string page, string theme) =>
		Path.Combine(Directory, Key(page, theme) + "-client.png");

	public static IReadOnlyList<ControlBounds> Bounds(string page, string theme)
	{
		var path = Path.Combine(Directory, "evidence", Key(page, theme) + ".json");
		using var json = JsonDocument.Parse(File.ReadAllText(path));
		var list = new List<ControlBounds>();
		foreach (var c in json.RootElement.GetProperty("controls").EnumerateArray())
		{
			list.Add(new ControlBounds(c.GetProperty("id").GetString()!, c.GetProperty("type").GetString()!,
				c.GetProperty("x").GetInt32(), c.GetProperty("y").GetInt32(),
				c.GetProperty("width").GetInt32(), c.GetProperty("height").GetInt32()));
		}

		return list;
	}
}
