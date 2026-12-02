namespace System.Windows.Controls;

/// <summary>
/// The corner pixels of a rounded Border as WPF rasterizes them. WPF flattens each corner's Bezier arc into 2^k
/// chords (the smallest k with r / k^2 within its tolerance), so a corner is inscribed in the true circle, and it
/// antialiases with 8 x 8 point samples taken at the pixel's top-left sub-cell corners, not centres. Cairo's
/// exact-area coverage of the same polygon differs by up to 0.1 per pixel along the curve, so each corner square
/// is computed here and composited as an alpha mask.
/// </summary>
sealed class RoundedRectChrome
{
	const double Kappa = 0.5522847498307936;
	const int Samples = 8;

	readonly int _width, _height;
	readonly double _shapeWidth, _shapeHeight, _fx, _fy;
	readonly double _t;
	readonly double[] _outer, _inner;
	readonly bool _hasInner;
	readonly int[] _size = new int[4];

	// (fx, fy) is the shape's fractional origin inside its pixel cell: the cell is the pixel box around the shape
	// and the corner squares are a pixel larger so the shifted corner stays inside.
	internal RoundedRectChrome(double width, double height, double t, double[] outer, double[] inner, bool hasInner,
		double fx = 0, double fy = 0)
	{
		bool shifted = fx != 0 || fy != 0;
		_fx = fx;
		_fy = fy;
		_width = shifted ? (int)Math.Ceiling(fx + width - 1e-9) : (int)Math.Round(width);
		_height = shifted ? (int)Math.Ceiling(fy + height - 1e-9) : (int)Math.Round(height);
		_shapeWidth = shifted ? width : _width;
		_shapeHeight = shifted ? height : _height;
		_t = t;
		_outer = outer;
		_inner = inner;
		_hasInner = hasInner;
		int max = Math.Min(_width, _height) / 2;
		for (int i = 0; i < 4; i++)
			_size[i] = outer[i] == 0 ? 0 : Math.Min((int)Math.Ceiling(outer[i]) + (shifted ? 2 : 1), max);
	}

	// Top-left origin of corner i's square (0 top-left, 1 top-right, 2 bottom-right, 3 bottom-left).
	(int X, int Y) Origin(int i) => i switch
	{
		0 => (0, 0),
		1 => (_width - _size[1], 0),
		2 => (_width - _size[2], _height - _size[2]),
		_ => (0, _height - _size[3]),
	};

	// Clips to the box without the corner squares.
	internal void ClipOutCorners(Cairo.Context cr)
	{
		cr.Rectangle(0, 0, _width, _height);
		for (int i = 0; i < 4; i++)
		{
			if (_size[i] == 0) continue;
			var (x, y) = Origin(i);
			cr.Rectangle(x, y, _size[i], _size[i]);
		}
		cr.FillRule = Cairo.FillRule.EvenOdd;
		cr.Clip();
		cr.FillRule = Cairo.FillRule.Winding;
	}

	// Composites the current source through each corner's coverage: the inner shape (fill) or outer minus inner (ring).
	// (dx, dy) is the box origin in the caller's user space.
	internal void PaintCorners(Cairo.Context cr, bool ring, double dx, double dy)
	{
		for (int i = 0; i < 4; i++)
		{
			int s = _size[i];
			if (s == 0) continue;
			var (ox, oy) = Origin(i);
			using var mask = new Cairo.ImageSurface(Cairo.Format.A8, s, s);
			mask.Flush();
			var row = new byte[s];
			for (int y = 0; y < s; y++)
			{
				for (int x = 0; x < s; x++)
					row[x] = Coverage(ox + x, oy + y, ring);
				System.Runtime.InteropServices.Marshal.Copy(row, 0, mask.DataPtr + y * mask.Stride, s);
			}
			mask.MarkDirty();
			cr.MaskSurface(mask, ox + dx, oy + dy);
		}
	}

	byte Coverage(int px, int py, bool ring)
	{
		int hits = 0;
		for (int a = 0; a < Samples; a++)
			for (int b = 0; b < Samples; b++)
			{
				double x = px + (double)a / Samples - _fx, y = py + (double)b / Samples - _fy;
				bool inOuter = Inside(x, y, 0, 0, _shapeWidth, _shapeHeight, _outer);
				bool inInner = _hasInner && Inside(x, y, _t, _t, _shapeWidth - _t, _shapeHeight - _t, _inner);
				if (ring ? inOuter && !inInner : inInner) hits++;
			}
		return (byte)Math.Round(hits * 255.0 / (Samples * Samples));
	}

	// Closed chord path of a rounded rect; radii are top-left, top-right, bottom-right, bottom-left.
	internal static void Path(Cairo.Context cr, double x, double y, double w, double h, double[] r)
	{
		double right = x + w, bottom = y + h;
		cr.NewSubPath();
		for (int i = 0; i < 4; i++)
		{
			Arc(i, x, y, right, bottom, r[i], out var p);
			foreach (var (px, py) in p) cr.LineTo(px, py);
		}
		cr.ClosePath();
	}

	static bool Inside(double px, double py, double x0, double y0, double x1, double y1, double[] r)
	{
		if (px < x0 || px >= x1 || py < y0 || py >= y1) return false;
		for (int i = 0; i < 4; i++)
		{
			double ri = r[i];
			if (ri <= 0) continue;
			bool left = i == 0 || i == 3, top = i < 2;
			double cx = left ? x0 + ri : x1 - ri, cy = top ? y0 + ri : y1 - ri;
			if (left ? px >= cx : px < cx) continue;
			if (top ? py >= cy : py < cy) continue;
			Arc(i, x0, y0, x1, y1, ri, out var arc);
			arc.Add((cx, cy));
			return Contains(arc, px, py);
		}
		return true;
	}

	static bool Contains(System.Collections.Generic.List<(double X, double Y)> poly, double px, double py)
	{
		bool inside = false;
		for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
		{
			var (xi, yi) = poly[i];
			var (xj, yj) = poly[j];
			if ((yi > py) != (yj > py) && px < (xj - xi) * (py - yi) / (yj - yi) + xi) inside = !inside;
		}
		return inside;
	}

	static int Chords(double radius)
	{
		int n = 1;
		while (radius / (n * n) > 0.58 && n < 64) n *= 2;
		return n;
	}

	// The chord vertices of corner i of the rect (x0, y0)-(x1, y1), sampled from WPF's Bezier arc at uniform
	// parameters. A zero radius is the corner point.
	static void Arc(int i, double x0, double y0, double x1, double y1, double r,
		out System.Collections.Generic.List<(double X, double Y)> points)
	{
		points = new();
		bool left = i == 0 || i == 3, top = i < 2;
		double cx = left ? x0 + r : x1 - r, cy = top ? y0 + r : y1 - r;
		// Unit direction from the centre to the arc's start and end, clockwise on screen.
		(double sx, double sy, double ex, double ey) = i switch
		{
			0 => (-1.0, 0.0, 0.0, -1.0),
			1 => (0.0, -1.0, 1.0, 0.0),
			2 => (1.0, 0.0, 0.0, 1.0),
			_ => (0.0, 1.0, -1.0, 0.0),
		};
		if (r == 0)
		{
			points.Add((left ? x0 : x1, top ? y0 : y1));
			return;
		}
		double p0x = cx + r * sx, p0y = cy + r * sy, p3x = cx + r * ex, p3y = cy + r * ey;
		double p1x = p0x + Kappa * r * ex, p1y = p0y + Kappa * r * ey;
		double p2x = p3x + Kappa * r * sx, p2y = p3y + Kappa * r * sy;
		int n = Chords(r);
		for (int k = 0; k <= n; k++)
		{
			double t = (double)k / n, u = 1 - t;
			points.Add((u * u * u * p0x + 3 * u * u * t * p1x + 3 * u * t * t * p2x + t * t * t * p3x,
				u * u * u * p0y + 3 * u * u * t * p1y + 3 * u * t * t * p2y + t * t * t * p3y));
		}
	}
}
