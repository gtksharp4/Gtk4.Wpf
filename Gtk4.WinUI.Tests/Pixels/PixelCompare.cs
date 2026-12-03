using System;

namespace Gtk4.WinUI.Tests.Pixels;

/// <summary>The outcome of comparing a rendered region with a reference capture.</summary>
sealed class PixelDiff
{
	public int Width { get; init; }

	public int Height { get; init; }

	/// <summary>Pixels where any channel differs by more than the tolerance.</summary>
	public int DiffPixels { get; init; }

	/// <summary>The largest single-channel difference found anywhere.</summary>
	public int WorstDelta { get; init; }

	public int WorstX { get; init; }

	public int WorstY { get; init; }

	public bool SizeMismatch { get; init; }

	public RgbaImage? DiffImage { get; init; }

	public double Fraction => Width * Height == 0 ? 0 : (double)DiffPixels / (Width * Height);

	public override string ToString() => SizeMismatch
		? "size differs"
		: $"{DiffPixels} px differ of {Width * Height} ({Fraction:P2}), worst channel delta {WorstDelta} at ({WorstX},{WorstY})";
}

static class PixelCompare
{
	/// <summary>Compares <paramref name="actual"/> with <paramref name="reference"/> channel by channel.</summary>
	public static PixelDiff Compare(RgbaImage reference, RgbaImage actual, int tolerance)
	{
		if (reference.Width != actual.Width || reference.Height != actual.Height)
		{
			return new PixelDiff { Width = reference.Width, Height = reference.Height, SizeMismatch = true };
		}

		var diff = new byte[reference.Width * reference.Height * 4];
		var count = 0;
		int worst = 0, wx = 0, wy = 0;
		for (var y = 0; y < reference.Height; y++)
		{
			for (var x = 0; x < reference.Width; x++)
			{
				var r = reference.At(x, y);
				var a = actual.At(x, y);
				var d = Math.Max(Math.Max(Math.Abs(r.R - a.R), Math.Abs(r.G - a.G)), Math.Abs(r.B - a.B));
				var i = (y * reference.Width + x) * 4;
				if (d > tolerance)
				{
					count++;
					diff[i] = 255;
					diff[i + 1] = (byte)Math.Max(0, 255 - d * 2);
					diff[i + 2] = (byte)Math.Max(0, 255 - d * 2);
				}
				else
				{
					var grey = (byte)(255 - (r.R + r.G + r.B) / 3 / 4);
					diff[i] = diff[i + 1] = diff[i + 2] = grey;
				}

				diff[i + 3] = 255;
				if (d > worst)
				{
					worst = d;
					wx = x;
					wy = y;
				}
			}
		}

		return new PixelDiff
		{
			Width = reference.Width, Height = reference.Height, DiffPixels = count, WorstDelta = worst, WorstX = wx,
			WorstY = wy, DiffImage = new RgbaImage(reference.Width, reference.Height, diff),
		};
	}

	/// <summary>A reference | actual | diff strip, for the failure artefact.</summary>
	public static RgbaImage SideBySide(RgbaImage reference, RgbaImage actual, RgbaImage diff)
	{
		var parts = new[] { reference, actual, diff };
		var gap = 4;
		var height = Math.Max(reference.Height, Math.Max(actual.Height, diff.Height));
		var width = reference.Width + actual.Width + diff.Width + gap * 2;
		var data = new byte[width * height * 4];
		for (var i = 0; i < data.Length; i += 4)
		{
			data[i] = 255;
			data[i + 1] = 0;
			data[i + 2] = 255;
			data[i + 3] = 255;
		}

		var left = 0;
		foreach (var part in parts)
		{
			for (var y = 0; y < part.Height; y++)
			{
				for (var x = 0; x < part.Width; x++)
				{
					var p = part.At(x, y);
					var i = (y * width + left + x) * 4;
					data[i] = p.R;
					data[i + 1] = p.G;
					data[i + 2] = p.B;
					data[i + 3] = 255;
				}
			}

			left += part.Width + gap;
		}

		return new RgbaImage(width, height, data);
	}
}
