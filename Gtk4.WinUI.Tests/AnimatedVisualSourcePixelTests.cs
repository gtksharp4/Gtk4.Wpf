using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.AnimatedVisuals;
using Microsoft.UI.Xaml.Media;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Each icon source drawn at its rest pose (progress 0) in an AnimatedIcon, compared with the Segoe Fluent Icons glyph
/// of the same icon rasterised from the font file at the same size. The icons were drawn after those glyphs, so the two
/// shapes must overlap closely: the test measures the overlap (intersection over union of the ink) after centring the
/// bounding boxes. Skips where the font file is not installed.
/// </summary>
public class AnimatedVisualSourcePixelTests : GtkTestBase
{
	const int Size = 48;

	/// <summary>Draws an icon on white and returns where it is dark.</summary>
	static bool[,] InkOf(IAnimatedVisualSource2 source)
	{
		var icon = new AnimatedIcon
		{
			Source = source, Width = Size, Height = Size, Foreground = new SolidColorBrush(Color.FromArgb(255, 0, 0, 0)),
		};
		var host = new Border
		{
			Width = Size, Height = Size, Child = icon, Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		};
		var window = new Window { NoActivate = true, Content = host };
		try
		{
			window.Activate();
			// The composition visual is drawn at window level, so the window is captured. Wait until the window covers
			// the host: a capture taken before the window reached its final size was smaller than the host's bounds
			// in it (IndexOutOfRange on a loaded CI runner).
			int x0 = 0, y0 = 0;
			bool Covered()
			{
				var w = window.Peer.Widget;
				if (!host.Peer.Widget.IsMapped || !host.Peer.Widget.ComputeBounds(w, out var b))
					return false;
				x0 = (int)Math.Round(b.X);
				y0 = (int)Math.Round(b.Y);
				return host.Peer.Widget.Width >= Size && w.Width >= x0 + Size && w.Height >= y0 + Size;
			}
			Assert.True(Pump(Covered), "not laid out");
			Pump(() => false, 500);
			Assert.True(Covered(), "the window no longer covers the host");
			// The widget paintable can render an empty (0x0) node until GTK draws the window again, which a loaded
			// machine delays past the wait above: capture until the capture covers the host.
			var pixels = WidgetPixels.Capture(window.Peer.Widget);
			bool CaptureCovers() => pixels.Width >= x0 + Size && pixels.Height >= y0 + Size;
			Pump(() =>
			{
				if (!CaptureCovers())
					pixels = WidgetPixels.Capture(window.Peer.Widget);
				return CaptureCovers();
			}, 3000);
			Assert.True(CaptureCovers(),
				$"the capture is {pixels.Width}x{pixels.Height}, smaller than the host at {x0},{y0} plus {Size} px");
			var ink = new bool[Size, Size];
			for (int y = 0; y < Size; y++)
				for (int x = 0; x < Size; x++)
				{
					var c = pixels.At(x0 + x, y0 + y);
					ink[y, x] = (c.R + c.G + c.B) / 3 < 128;
				}
			return ink;
		}
		finally
		{
			window.Close();
		}
	}

	static int Count(bool[,] mask)
	{
		int n = 0;
		foreach (bool b in mask)
			if (b)
				n++;
		return n;
	}

	/// <summary>The bounding box of the ink: left, top, right, bottom (exclusive).</summary>
	static (int Left, int Top, int Right, int Bottom) Box(bool[,] mask)
	{
		int l = int.MaxValue, t = int.MaxValue, r = -1, b = -1;
		for (int y = 0; y < Size; y++)
			for (int x = 0; x < Size; x++)
				if (mask[y, x])
				{
					l = Math.Min(l, x);
					r = Math.Max(r, x + 1);
					t = Math.Min(t, y);
					b = Math.Max(b, y + 1);
				}
		return (l, t, r, b);
	}

	/// <summary>The glyph of the font, scaled and moved so that its bounding box lines up with the ink of the icon.</summary>
	static bool[,] GlyphOver(bool[,] icon, IconFontGlyph glyph, bool mirrorX)
	{
		var box = Box(icon);
		var g = glyph.Bounds();
		double scale = Math.Max(box.Right - box.Left, box.Bottom - box.Top) / Math.Max(g.Right - g.Left, g.Bottom - g.Top);
		return glyph.Rasterize(Size, scale, (box.Left + box.Right) / 2.0, (box.Top + box.Bottom) / 2.0, mirrorX);
	}

	/// <summary>Intersection over union of two masks.</summary>
	static double Overlap(bool[,] a, bool[,] b)
	{
		int both = 0, either = 0;
		for (int y = 0; y < Size; y++)
			for (int x = 0; x < Size; x++)
			{
				if (a[y, x] && b[y, x]) both++;
				if (a[y, x] || b[y, x]) either++;
			}
		return either == 0 ? 0 : (double)both / either;
	}

	static IAnimatedVisualSource2 Make(string name) => name switch
	{
		"Back" => new AnimatedBackVisualSource(),
		"Find" => new AnimatedFindVisualSource(),
		"GlobalNavigationButton" => new AnimatedGlobalNavigationButtonVisualSource(),
		"Settings" => new AnimatedSettingsVisualSource(),
		"ChevronDownSmall" => new AnimatedChevronDownSmallVisualSource(),
		"ChevronRightDownSmall" => new AnimatedChevronRightDownSmallVisualSource(),
		_ => new AnimatedChevronUpDownSmallVisualSource(),
	};

	// The code point of each icon at its rest pose (Find is the mirror image of the glyph, as shipped by WinUI): ChevronRightDown rests on the down chevron (state "NormalOn"),
	// ChevronUpDown on the up chevron.
	[Theory]
	[InlineData("Back", 0xE72B, 0.72)]
	[InlineData("Find", 0xE721, 0.82, true)]
	[InlineData("GlobalNavigationButton", 0xE700, 0.58)]
	[InlineData("Settings", 0xE713, 0.67)]
	[InlineData("ChevronDownSmall", 0xE96E, 0.60)]
	[InlineData("ChevronRightDownSmall", 0xE96E, 0.60)]
	[InlineData("ChevronUpDownSmall", 0xE96D, 0.61)]
	public void The_rest_pose_overlaps_the_fluent_glyph(string name, int codePoint, double minimum, bool mirrored = false)
	{
		string? font = IconFontGlyph.FindFontFile();
		Assert.SkipWhen(font == null, "The Segoe Fluent Icons font file is not installed.");
		Run(() =>
		{
			var ink = InkOf(Make(name));
			Assert.True(Count(ink) > 40, "the icon draws nothing");
			var reference = GlyphOver(ink, IconFontGlyph.Load(font!, codePoint, Size), mirrored);
			double overlap = Overlap(ink, reference);
			Assert.True(overlap >= minimum, $"{name}: overlap with U+{codePoint:X4} is {overlap:F3}, wanted {minimum}");
		});
	}
	[Theory]
	[InlineData("Back")]
	[InlineData("Find")]
	[InlineData("GlobalNavigationButton")]
	[InlineData("Settings")]
	[InlineData("ChevronUpDownSmall")]
	public void The_rest_pose_is_closer_to_its_own_glyph_than_to_the_glyphs_of_the_other_icons(string name)
	{
		string? font = IconFontGlyph.FindFontFile();
		Assert.SkipWhen(font == null, "The Segoe Fluent Icons font file is not installed.");
		Run(() =>
		{
			var glyphs = new (string Name, int CodePoint, bool Mirrored)[]
			{
				("Back", 0xE72B, false), ("Find", 0xE721, true), ("GlobalNavigationButton", 0xE700, false),
				("Settings", 0xE713, false), ("ChevronUpDownSmall", 0xE96D, false), ("ChevronDownSmall", 0xE96E, false),
			};
			var ink = InkOf(Make(name));
			double own = 0, other = 0;
			foreach (var (glyphName, codePoint, mirrored) in glyphs)
			{
				double overlap = Overlap(ink, GlyphOver(ink, IconFontGlyph.Load(font!, codePoint, Size), mirrored));
				if (glyphName == name)
					own = overlap;
				else
					other = Math.Max(other, overlap);
			}
			Assert.True(own > other + 0.1, $"{name}: own glyph {own:F3}, best other {other:F3}");
		});
	}
}
