using System;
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
/// window and compares it pixel by pixel with the capture of real WinUI under docs/winui/reference/controls.
/// Set WINUI_FIDELITY_REPORT to a file to append one measurement line per case (this feeds docs/winui/fidelity.md).
/// </summary>
public class ReferencePixelTests : GtkTestBase
{
	/// <summary>Largest per-channel difference that still counts as the same pixel.</summary>
	const int Tolerance = 6;

	public static TheoryData<string, string> Cases()
	{
		var data = new TheoryData<string, string>();
		foreach (var page in ReferencePage.Names)
			foreach (var theme in new[] { "Light", "Dark" })
				data.Add(page, theme);
		return data;
	}

	static RgbaImage Render(ReferencePage page)
	{
		var window = new Window { NoActivate = true, Content = page.Root };
		try
		{
			window.Activate();
			Assert.True(Pump(() => page.Root.Peer.Widget.IsMapped && page.Root.Peer.Widget.Width > 0), "not laid out");
			Pump(() => false, 700);
			var pixels = WidgetPixels.Capture(page.Root.Peer.Widget);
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

			return new RgbaImage(pixels.Width, pixels.Height, rgba);
		}
		finally
		{
			window.Close();
		}
	}

	/// <summary>Renders and compares; returns the page diff and the per-control diffs.</summary>
	static (PixelDiff Page, string Controls) Measure(string pageName, string themeName)
	{
		var theme = Enum.Parse<ElementTheme>(themeName);
		var actual = Render(ReferencePage.Build(pageName, theme));
		var dump = Environment.GetEnvironmentVariable("WINUI_FIDELITY_DUMP");
		if (!string.IsNullOrEmpty(dump))
			actual.Save(Path.Combine(dump, ReferenceCaptures.Key(pageName, themeName) + "-actual.png"));
		var reference = RgbaImage.Load(ReferenceCaptures.ImagePath(pageName, themeName))
			.Crop(0, 0, (int)ReferencePage.Width, (int)ReferencePage.Height);
		var diff = PixelCompare.Compare(reference, actual, Tolerance);
		var perControl = new StringBuilder();
		if (!diff.SizeMismatch)
		{
			foreach (var c in ReferenceCaptures.Bounds(pageName, themeName))
			{
				var d = PixelCompare.Compare(reference.Crop(c.X, c.Y, c.Width, c.Height),
					actual.Crop(c.X, c.Y, c.Width, c.Height), Tolerance);
				perControl.Append(CultureInfo.InvariantCulture, $"{c.Id}={d.DiffPixels}/{d.WorstDelta}; ");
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
					diff.WorstDelta, diff.Width * diff.Height, perControl.ToString().Trim()) + Environment.NewLine);
		}

		return (diff, perControl.ToString());
	}

	[Theory]
	[MemberData(nameof(Cases))]
	public void The_layer_renders_the_page_like_real_WinUI(string page, string theme)
	{
		Run(() =>
		{
			if (Environment.GetEnvironmentVariable("WINUI_FIDELITY_DUMP") == null)
				WinUiFont.Require();
			var (diff, controls) = Measure(page, theme);
			Assert.False(diff.SizeMismatch, "The rendered page and the capture differ in size.");
			Assert.True(diff.DiffPixels == 0, $"{page} {theme}: {diff}. Per control (px/worst): {controls}");
		});
	}
}
