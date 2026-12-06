using System;
using System.Collections.Generic;
using System.IO;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The outline of one glyph of the Segoe Fluent Icons font file, rasterised without GTK: the reference an animated icon
/// is compared with (the font cannot be drawn through the text engine on every machine, and not at all on Linux).
/// Reads the TrueType tables cmap (formats 4 and 12), head, maxp, loca and glyf (simple and composite glyphs).
/// </summary>
sealed class IconFontGlyph
{
	readonly List<List<(double X, double Y)>> _contours = new List<List<(double, double)>>();

	IconFontGlyph()
	{
	}

	/// <summary>The font file of the platform, or null where there is none.</summary>
	public static string? FindFontFile()
	{
		var candidates = new List<string>();
		string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
		if (!string.IsNullOrEmpty(windows))
			candidates.Add(Path.Combine(windows, "Fonts", "SegoeIcons.ttf"));
		string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		if (!string.IsNullOrEmpty(local))
			candidates.Add(Path.Combine(local, "Microsoft", "Windows", "Fonts", "SegoeIcons.ttf"));
		foreach (var path in candidates)
			if (File.Exists(path))
				return path;
		return null;
	}

	/// <summary>The glyph of a code point, with the em square scaled to <paramref name="emPixels"/>; y points down.</summary>
	public static IconFontGlyph Load(string fontFile, int codePoint, double emPixels)
	{
		var data = File.ReadAllBytes(fontFile);
		var tables = new Dictionary<string, (int Offset, int Length)>();
		int count = U16(data, 4);
		for (int i = 0; i < count; i++)
		{
			int at = 12 + i * 16;
			tables[System.Text.Encoding.ASCII.GetString(data, at, 4)] = ((int)U32(data, at + 8), (int)U32(data, at + 12));
		}
		int head = tables["head"].Offset;
		int unitsPerEm = U16(data, head + 18);
		bool longLoca = S16(data, head + 50) != 0;
		int glyphId = GlyphIndex(data, tables["cmap"].Offset, codePoint);
		if (glyphId == 0)
			throw new InvalidOperationException("U+" + codePoint.ToString("X4") + " is not in " + fontFile);
		var glyph = new IconFontGlyph();
		double scale = emPixels / unitsPerEm;
		glyph.AddGlyph(data, tables, longLoca, glyphId, scale, 0, 0, 0);
		return glyph;
	}

	void AddGlyph(byte[] data, Dictionary<string, (int Offset, int Length)> tables, bool longLoca, int glyphId,
		double scale, double dx, double dy, int depth)
	{
		int loca = tables["loca"].Offset, glyf = tables["glyf"].Offset;
		int start = longLoca ? (int)U32(data, loca + glyphId * 4) : U16(data, loca + glyphId * 2) * 2;
		int end = longLoca ? (int)U32(data, loca + glyphId * 4 + 4) : U16(data, loca + glyphId * 2 + 2) * 2;
		if (end <= start)
			return;
		int p = glyf + start;
		int contourCount = S16(data, p);
		p += 10;
		if (contourCount < 0)
		{
			if (depth > 4)
				return;
			bool more = true;
			while (more)
			{
				int flags = U16(data, p), component = U16(data, p + 2);
				p += 4;
				int ox, oy;
				if ((flags & 1) != 0)
				{
					ox = S16(data, p);
					oy = S16(data, p + 2);
					p += 4;
				}
				else
				{
					ox = (sbyte)data[p];
					oy = (sbyte)data[p + 1];
					p += 2;
				}
				if ((flags & 8) != 0) p += 2;
				else if ((flags & 0x40) != 0) p += 4;
				else if ((flags & 0x80) != 0) p += 8;
				AddGlyph(data, tables, longLoca, component, scale, dx + ox * scale, dy - oy * scale, depth + 1);
				more = (flags & 0x20) != 0;
			}
			return;
		}
		var ends = new int[contourCount];
		for (int i = 0; i < contourCount; i++)
			ends[i] = U16(data, p + i * 2);
		p += contourCount * 2;
		int instructions = U16(data, p);
		p += 2 + instructions;
		int points = contourCount == 0 ? 0 : ends[contourCount - 1] + 1;
		var flagList = new byte[points];
		for (int i = 0; i < points;)
		{
			byte flag = data[p++];
			flagList[i++] = flag;
			if ((flag & 8) != 0)
			{
				int repeat = data[p++];
				while (repeat-- > 0 && i < points)
					flagList[i++] = flag;
			}
		}
		var xs = new double[points];
		var ys = new double[points];
		int value = 0;
		for (int i = 0; i < points; i++)
		{
			byte flag = flagList[i];
			if ((flag & 2) != 0)
			{
				int d = data[p++];
				value += (flag & 16) != 0 ? d : -d;
			}
			else if ((flag & 16) == 0)
			{
				value += S16(data, p);
				p += 2;
			}
			xs[i] = value;
		}
		value = 0;
		for (int i = 0; i < points; i++)
		{
			byte flag = flagList[i];
			if ((flag & 4) != 0)
			{
				int d = data[p++];
				value += (flag & 32) != 0 ? d : -d;
			}
			else if ((flag & 32) == 0)
			{
				value += S16(data, p);
				p += 2;
			}
			ys[i] = value;
		}
		int first = 0;
		foreach (int last in ends)
		{
			AddContour(xs, ys, flagList, first, last, scale, dx, dy);
			first = last + 1;
		}
	}

	void AddContour(double[] xs, double[] ys, byte[] flags, int first, int last, double scale, double dx, double dy)
	{
		int n = last - first + 1;
		if (n < 2)
			return;
		var contour = new List<(double X, double Y)>();
		(double X, double Y) Pt(int i) => (xs[first + i % n] * scale + dx, -ys[first + i % n] * scale + dy);
		bool On(int i) => (flags[first + i % n] & 1) != 0;
		// Start at an on-curve point; when there is none, at the midpoint of the first two off-curve points.
		int s = 0;
		while (s < n && !On(s)) s++;
		(double X, double Y) startPoint;
		if (s == n)
		{
			var a = Pt(0);
			var b = Pt(1);
			startPoint = ((a.X + b.X) / 2, (a.Y + b.Y) / 2);
			s = 1;
			contour.Add(startPoint);
			(double X, double Y) current = startPoint;
			for (int k = 0; k < n; k++)
			{
				var c = Pt(s + k);
				var next = Pt(s + k + 1);
				var mid = ((c.X + next.X) / 2, (c.Y + next.Y) / 2);
				Quad(contour, current, c, mid);
				current = mid;
			}
		}
		else
		{
			startPoint = Pt(s);
			contour.Add(startPoint);
			(double X, double Y) current = startPoint;
			for (int k = 1; k <= n; k++)
			{
				int i = s + k;
				if (On(i))
				{
					current = Pt(i);
					contour.Add(current);
				}
				else
				{
					var c = Pt(i);
					var next = Pt(i + 1);
					(double X, double Y) end = On(i + 1) ? next : ((c.X + next.X) / 2, (c.Y + next.Y) / 2);
					Quad(contour, current, c, end);
					current = end;
					if (On(i + 1))
						k++;
				}
			}
		}
		_contours.Add(contour);
	}

	static void Quad(List<(double X, double Y)> into, (double X, double Y) a, (double X, double Y) c, (double X, double Y) b)
	{
		const int steps = 8;
		for (int i = 1; i <= steps; i++)
		{
			double t = (double)i / steps, u = 1 - t;
			into.Add((u * u * a.X + 2 * u * t * c.X + t * t * b.X, u * u * a.Y + 2 * u * t * c.Y + t * t * b.Y));
		}
	}

	/// <summary>The bounding box of the outline.</summary>
	public (double Left, double Top, double Right, double Bottom) Bounds()
	{
		double l = double.MaxValue, t = double.MaxValue, r = double.MinValue, b = double.MinValue;
		foreach (var contour in _contours)
			foreach (var (x, y) in contour)
			{
				l = Math.Min(l, x);
				t = Math.Min(t, y);
				r = Math.Max(r, x);
				b = Math.Max(b, y);
			}
		return (l, t, r, b);
	}

	/// <summary>
	/// A coverage mask of <paramref name="size"/> x <paramref name="size"/> pixels (true where the glyph covers the pixel
	/// centre; non-zero winding) with the centre of the outline's bounding box moved to (<paramref name="centreX"/>,
	/// <paramref name="centreY"/>) and the outline scaled by <paramref name="scale"/> about it, mirrored left to right
	/// when <paramref name="mirrorX"/> is set.
	/// </summary>
	public bool[,] Rasterize(int size, double scale, double centreX, double centreY, bool mirrorX = false)
	{
		var bounds = Bounds();
		double gx = (bounds.Left + bounds.Right) / 2, gy = (bounds.Top + bounds.Bottom) / 2;
		var mask = new bool[size, size];
		for (int y = 0; y < size; y++)
			for (int x = 0; x < size; x++)
				mask[y, x] = Winding((mirrorX ? -1 : 1) * (x + 0.5 - centreX) / scale + gx, (y + 0.5 - centreY) / scale + gy) != 0;
		return mask;
	}

	int Winding(double px, double py)
	{
		int winding = 0;
		foreach (var contour in _contours)
		{
			for (int i = 0; i < contour.Count; i++)
			{
				var (x0, y0) = contour[i];
				var (x1, y1) = contour[(i + 1) % contour.Count];
				if (y0 <= py)
				{
					if (y1 > py && (x1 - x0) * (py - y0) - (px - x0) * (y1 - y0) > 0)
						winding++;
				}
				else if (y1 <= py && (x1 - x0) * (py - y0) - (px - x0) * (y1 - y0) < 0)
				{
					winding--;
				}
			}
		}
		return winding;
	}

	static int GlyphIndex(byte[] data, int cmap, int codePoint)
	{
		int tableCount = U16(data, cmap + 2);
		for (int i = 0; i < tableCount; i++)
		{
			int offset = cmap + (int)U32(data, cmap + 4 + i * 8 + 4);
			int format = U16(data, offset);
			if (format == 12)
			{
				int groups = (int)U32(data, offset + 12);
				for (int g = 0; g < groups; g++)
				{
					int at = offset + 16 + g * 12;
					uint startCode = U32(data, at), endCode = U32(data, at + 4), startGlyph = U32(data, at + 8);
					if (codePoint >= startCode && codePoint <= endCode)
						return (int)(startGlyph + codePoint - startCode);
				}
			}
			else if (format == 4 && codePoint <= 0xFFFF)
			{
				int segCount = U16(data, offset + 6) / 2;
				int endCodes = offset + 14, startCodes = endCodes + segCount * 2 + 2;
				int deltas = startCodes + segCount * 2, rangeOffsets = deltas + segCount * 2;
				for (int s = 0; s < segCount; s++)
				{
					if (codePoint > U16(data, endCodes + s * 2))
						continue;
					if (codePoint < U16(data, startCodes + s * 2))
						break;
					int rangeOffset = U16(data, rangeOffsets + s * 2);
					int delta = S16(data, deltas + s * 2);
					if (rangeOffset == 0)
						return (codePoint + delta) & 0xFFFF;
					int at = rangeOffsets + s * 2 + rangeOffset + (codePoint - U16(data, startCodes + s * 2)) * 2;
					int glyph = U16(data, at);
					return glyph == 0 ? 0 : (glyph + delta) & 0xFFFF;
				}
			}
		}
		return 0;
	}

	static int U16(byte[] d, int p) => (d[p] << 8) | d[p + 1];

	static int S16(byte[] d, int p) => (short)((d[p] << 8) | d[p + 1]);

	static uint U32(byte[] d, int p) => ((uint)d[p] << 24) | ((uint)d[p + 1] << 16) | ((uint)d[p + 2] << 8) | d[p + 3];
}
