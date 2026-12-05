using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Gtk4.WinUI.Tests.Pixels;
using Microsoft.UI.Xaml;
using ReferenceApp;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Renders each reference page (the same C# tree the real WinUI 3 reference app shows) through the layer in a real GTK
/// window and compares it with the capture of real WinUI under docs/winui/reference/controls: the pixels of the page
/// and the bounds of every control (UI Automation bounds of the real app). The layer does not match yet, so each case
/// is held to the baseline measured in docs/winui/fidelity.md: it may get better, never worse. Set
/// WINUI_FIDELITY_REPORT to a file to append one measurement line per case (the numbers of fidelity.md), and
/// WINUI_FIDELITY_DUMP to a directory to also save what the layer rendered (this also skips the font gate).
/// </summary>
public class ReferencePixelTests : GtkTestBase
{
	/// <summary>Largest per-channel difference that still counts as the same pixel.</summary>
	const int Tolerance = 6;

	/// <summary>Pixels of run-to-run jitter (text anti-aliasing, caret) allowed on top of a baseline.</summary>
	const int Jitter = 40;

	public static TheoryData<string, string> Cases()
	{
		var data = new TheoryData<string, string>();
		foreach (var page in ReferencePage.Names)
			foreach (var theme in new[] { "Light", "Dark" })
				data.Add(page, theme);
		return data;
	}

	sealed record Rendered(RgbaImage Image, Dictionary<string, (int X, int Y, int W, int H)> Bounds);

	// A slow runner may still be applying a theme or layout pass after the fixed wait: capture until two consecutive
	// captures are identical (bounded), so the ratchet compares the settled frame, not a frame in flight.
	static WidgetPixels SettledCapture(Gtk.Widget widget)
	{
		var previous = WidgetPixels.Capture(widget);
		for (int attempt = 0; attempt < 20; attempt++)
		{
			Pump(() => false, 100);
			var current = WidgetPixels.Capture(widget);
			if (SamePixels(previous, current))
				return current;
			previous = current;
		}
		return previous;
	}

	static bool SamePixels(WidgetPixels a, WidgetPixels b)
	{
		if (a.Width != b.Width || a.Height != b.Height)
			return false;
		for (int y = 0; y < a.Height; y++)
			for (int x = 0; x < a.Width; x++)
				if (a.At(x, y) != b.At(x, y))
					return false;
		return true;
	}

	static Rendered Render(ReferencePage page)
	{
		var window = new Window { NoActivate = true, Content = page.Root };
		// The reference captures have no pointer over them; where the desktop pointer rests over the new window (the
		// CI runner) a control under it would draw its hover state. Pointer picking skips a non-targetable subtree.
		page.Root.Peer.Widget.CanTarget = false;
		try
		{
			window.Activate();
			Assert.True(Pump(() => page.Root.Peer.Widget.IsMapped && page.Root.Peer.Widget.Width > 0), "not laid out");
			// The reference app was never given focus: drop the focus the activation gave the first control.
			System.Windows.Input.Keyboard.ClearFocus();
			Pump(() => false, 700);
			var pixels = SettledCapture(page.Root.Peer.Widget);
			var rgba = new byte[pixels.Width * pixels.Height * 4];
			for (var y = 0; y < pixels.Height; y++)
				for (var x = 0; x < pixels.Width; x++)
				{
					var p = pixels.At(x, y);
					var i = (y * pixels.Width + x) * 4;
					rgba[i] = p.R;
					rgba[i + 1] = p.G;
					rgba[i + 2] = p.B;
					rgba[i + 3] = 255;
				}

			var bounds = new Dictionary<string, (int, int, int, int)>();
			foreach (var control in page.Controls)
				if (control.Value.Peer.Widget.ComputeBounds(page.Root.Peer.Widget, out var b))
					bounds[control.Key] = ((int)Math.Round(b.X), (int)Math.Round(b.Y), (int)Math.Round(b.Width),
						(int)Math.Round(b.Height));
			return new Rendered(new RgbaImage(pixels.Width, pixels.Height, rgba), bounds);
		}
		finally
		{
			window.Close();
		}
	}

	sealed record Measurement(
		PixelDiff Page, string PerControl, int GeometryDelta, string GeometryDetail, string Missing);

	static Measurement Measure(string pageName, string themeName)
	{
		var theme = Enum.Parse<ElementTheme>(themeName);
		var page = ReferencePage.Build(pageName, theme);
		var tracked = new HashSet<string>(page.Controls.Select(c => c.Key));
		var rendered = Render(page);
		var actual = rendered.Image;
		var dump = Environment.GetEnvironmentVariable("WINUI_FIDELITY_DUMP");
		if (!string.IsNullOrEmpty(dump))
			actual.Save(Path.Combine(dump, ReferenceCaptures.Key(pageName, themeName) + "-actual.png"));
		var reference = RgbaImage.Load(ReferenceCaptures.ImagePath(pageName, themeName))
			.Crop(0, 0, (int)ReferencePage.Width, (int)ReferencePage.Height);
		var diff = PixelCompare.Compare(reference, actual, Tolerance);
		var perControl = new StringBuilder();
		var geometry = new StringBuilder();
		var evidence = ReferenceCaptures.Bounds(pageName, themeName);
		var missing = tracked.Where(id => !evidence.Any(c => c.Id == id) || !rendered.Bounds.ContainsKey(id))
			.OrderBy(id => id, StringComparer.Ordinal).ToList();
		var worstGeometry = 0;
		if (!diff.SizeMismatch)
		{
			foreach (var c in evidence.Where(c => tracked.Contains(c.Id)))
			{
				var d = PixelCompare.Compare(reference.Crop(c.X, c.Y, c.Width, c.Height),
					actual.Crop(c.X, c.Y, c.Width, c.Height), Tolerance);
				perControl.Append(CultureInfo.InvariantCulture, $"{c.Id}={d.DiffPixels}/{d.WorstDelta}; ");
				if (rendered.Bounds.TryGetValue(c.Id, out var b))
				{
					var delta = new[] { b.X - c.X, b.Y - c.Y, b.W - c.Width, b.H - c.Height }.Max(Math.Abs);
					worstGeometry = Math.Max(worstGeometry, delta);
					geometry.Append(CultureInfo.InvariantCulture,
						$"{c.Id}: real {c.X},{c.Y} {c.Width}x{c.Height}, layer {b.X},{b.Y} {b.W}x{b.H}; ");
				}
			}

			if (diff.DiffPixels > 0)
			{
				var dir = Path.Combine(AppContext.BaseDirectory, "pixel-diffs");
				PixelCompare.SideBySide(reference, actual, diff.DiffImage!)
					.Save(Path.Combine(dir, ReferenceCaptures.Key(pageName, themeName) + "-diff.png"));
			}
		}

		var report = Environment.GetEnvironmentVariable("WINUI_FIDELITY_REPORT");
		if (!string.IsNullOrEmpty(report))
		{
			lock (typeof(ReferencePixelTests))
				File.AppendAllText(report, string.Join("|", pageName, themeName, diff.SizeMismatch ? -1 : diff.DiffPixels,
					diff.WorstDelta, diff.Width * diff.Height, worstGeometry, perControl.ToString().Trim(),
					geometry.ToString().Trim()) + Environment.NewLine);
		}

		return new Measurement(diff, perControl.ToString(), worstGeometry, geometry.ToString(),
			string.Join(", ", missing));
	}

	static void RequireFont()
	{
		if (Environment.GetEnvironmentVariable("WINUI_FIDELITY_DUMP") == null)
			WinUiFont.Require();
	}

	/// <summary>
	/// The baseline of docs/winui/fidelity.md: the pixels that differ (past <see cref="Tolerance"/>) and the largest
	/// bounds difference in pixels, measured when the harness was added. Lower these when the layer improves.
	/// </summary>
	static readonly Dictionary<string, (int Pixels, int Geometry)> Baseline = new()
	{
		["button-dark"] = (199, 1),
		["button-light"] = (305, 1),
		["checkbox-dark"] = (1288, 0),
		["checkbox-light"] = (1297, 0),
		["combobox-dark"] = (1573, 8),
		["combobox-light"] = (1584, 8),
		["infobar-dark"] = (2516, 0),
		["infobar-light"] = (2618, 0),
		["listview-dark"] = (1001, 0),
		["listview-light"] = (999, 0),
		["navigationview-dark"] = (1795, 0),
		["navigationview-light"] = (1726, 0),
		["progressbar-dark"] = (10, 0),
		["progressbar-light"] = (9, 0),
		["radiobutton-dark"] = (1060, 0),
		["radiobutton-light"] = (1120, 0),
		["slider-dark"] = (3341, 2),
		["slider-light"] = (3273, 2),
		["textbox-dark"] = (2626, 0),
		["textbox-light"] = (3130, 0),
		["togglebutton-dark"] = (722, 1),
		["togglebutton-light"] = (827, 1),
		["toggleswitch-dark"] = (721, 1),
		["toggleswitch-light"] = (744, 1),
	};

	static (int Pixels, int Geometry) BaselineOf(string page, string theme) =>
		Baseline.TryGetValue(ReferenceCaptures.Key(page, theme), out var b)
			? b : throw new InvalidOperationException("No baseline for " + page + " " + theme + " in fidelity.md.");

	[Theory]
	[MemberData(nameof(Cases))]
	public void The_page_pixels_are_no_further_from_real_WinUI_than_the_baseline(string page, string theme)
	{
		Run(() =>
		{
			RequireFont();
			var m = Measure(page, theme);
			Assert.False(m.Page.SizeMismatch, "The rendered page and the capture differ in size.");
			var allowed = BaselineOf(page, theme).Pixels + Jitter;
			Assert.True(m.Page.DiffPixels <= allowed,
				$"{page} {theme}: {m.Page} but the baseline is {allowed} px. Per control (px/worst): {m.PerControl}");
		});
	}

	[Theory]
	[MemberData(nameof(Cases))]
	public void The_control_bounds_are_no_further_from_real_WinUI_than_the_baseline(string page, string theme)
	{
		Run(() =>
		{
			RequireFont();
			var m = Measure(page, theme);
			Assert.False(m.Page.SizeMismatch, "The rendered page and the capture differ in size: no geometry was compared.");
			Assert.True(m.Missing.Length == 0, $"{page} {theme}: no bounds in the capture or in the layer for: {m.Missing}.");
			var allowed = BaselineOf(page, theme).Geometry;
			Assert.True(m.GeometryDelta <= allowed,
				$"{page} {theme}: bounds differ by up to {m.GeometryDelta} px but the baseline is {allowed}. {m.GeometryDetail}");
		});
	}
}
