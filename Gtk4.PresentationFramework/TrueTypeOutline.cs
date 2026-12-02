using System.Collections.Generic;

namespace System.Windows;

/// <summary>
/// The outline of one glyph of a TrueType font file, read straight from its tables (cmap format 4, loca, glyf), so the
/// glyph can be rasterised without the platform text stack resolving the font by name. Only simple glyphs are read.
/// </summary>
sealed class TrueTypeOutline
{
	readonly byte[] _data;
	readonly Dictionary<string, (int Offset, int Length)> _tables = new();

	/// <summary>Font units per em.</summary>
	internal int UnitsPerEm { get; }

	/// <summary>The contours of the glyph, as (x, y, on-curve) points in font units, y up.</summary>
	internal List<List<(double X, double Y, bool On)>> Contours { get; } = new();

	/// <summary>The advance of the glyph in font units.</summary>
	internal int Advance { get; private set; }

	TrueTypeOutline(byte[] data)
	{
		_data = data;
		int count = U16(4);
		for (int i = 0; i < count; i++)
		{
			int rec = 12 + i * 16;
			string tag = System.Text.Encoding.ASCII.GetString(data, rec, 4);
			_tables[tag] = ((int)U32(rec + 8), (int)U32(rec + 12));
		}
		UnitsPerEm = U16(_tables["head"].Offset + 18);
	}

	/// <summary>Reads the glyph for <paramref name="ch"/>, or null when the font lacks it or it is not a simple glyph.</summary>
	internal static TrueTypeOutline? Read(string path, char ch)
	{
		try
		{
			var font = new TrueTypeOutline(System.IO.File.ReadAllBytes(path));
			return font.Load(ch) ? font : null;
		}
		catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException
				or KeyNotFoundException or ArgumentException or IndexOutOfRangeException)
		{
			return null;
		}
	}

	bool Load(char ch)
	{
		int glyph = GlyphIndex(ch);
		if (glyph <= 0)
			return false;
		int hhea = _tables["hhea"].Offset, hmtx = _tables["hmtx"].Offset;
		int metrics = U16(hhea + 34);
		Advance = U16(hmtx + 4 * Math.Min(glyph, metrics - 1));
		int head = _tables["head"].Offset;
		bool longLoca = S16(head + 50) != 0;
		int loca = _tables["loca"].Offset;
		uint start = longLoca ? U32(loca + 4 * glyph) : (uint)U16(loca + 2 * glyph) * 2;
		uint end = longLoca ? U32(loca + 4 * glyph + 4) : (uint)U16(loca + 2 * glyph + 2) * 2;
		if (end <= start)
			return false;
		int p = _tables["glyf"].Offset + (int)start;
		int contours = S16(p);
		if (contours <= 0)
			return false;
		p += 10;
		var ends = new int[contours];
		for (int i = 0; i < contours; i++, p += 2)
			ends[i] = U16(p);
		int points = ends[contours - 1] + 1;
		p += 2 + U16(p);
		var flags = new byte[points];
		for (int i = 0; i < points; i++)
		{
			byte f = _data[p++];
			flags[i] = f;
			if ((f & 8) != 0)
			{
				int repeat = _data[p++];
				while (repeat-- > 0 && i + 1 < points)
					flags[++i] = f;
			}
		}
		var xs = new int[points];
		var ys = new int[points];
		p = Coordinates(p, flags, xs, 2, 16);
		Coordinates(p, flags, ys, 4, 32);
		int first = 0;
		foreach (int last in ends)
		{
			var contour = new List<(double, double, bool)>();
			for (int i = first; i <= last; i++)
				contour.Add((xs[i], ys[i], (flags[i] & 1) != 0));
			Contours.Add(contour);
			first = last + 1;
		}
		return true;
	}

	int Coordinates(int p, byte[] flags, int[] values, int shortBit, int sameBit)
	{
		int v = 0;
		for (int i = 0; i < flags.Length; i++)
		{
			int f = flags[i];
			if ((f & shortBit) != 0)
			{
				int d = _data[p++];
				v += (f & sameBit) != 0 ? d : -d;
			}
			else if ((f & sameBit) == 0)
			{
				v += S16(p);
				p += 2;
			}
			values[i] = v;
		}
		return p;
	}

	int GlyphIndex(char ch)
	{
		int cmap = _tables["cmap"].Offset;
		int tables = U16(cmap + 2);
		for (int i = 0; i < tables; i++)
		{
			int rec = cmap + 4 + i * 8;
			if (U16(rec) != 3 || U16(rec + 2) != 1)
				continue;
			int sub = cmap + (int)U32(rec + 4);
			if (U16(sub) != 4)
				continue;
			int segs = U16(sub + 6) / 2;
			int endCodes = sub + 14, startCodes = endCodes + segs * 2 + 2;
			int deltas = startCodes + segs * 2, offsets = deltas + segs * 2;
			for (int s = 0; s < segs; s++)
			{
				if (ch > U16(endCodes + 2 * s))
					continue;
				if (ch < U16(startCodes + 2 * s))
					return 0;
				int range = U16(offsets + 2 * s);
				if (range == 0)
					return (ch + S16(deltas + 2 * s)) & 0xFFFF;
				int g = U16(offsets + 2 * s + range + 2 * (ch - U16(startCodes + 2 * s)));
				return g == 0 ? 0 : (g + S16(deltas + 2 * s)) & 0xFFFF;
			}
		}
		return 0;
	}

	int U16(int p) => (_data[p] << 8) | _data[p + 1];

	int S16(int p) => (short)U16(p);

	uint U32(int p) => ((uint)U16(p) << 16) | (uint)U16(p + 2);
}
