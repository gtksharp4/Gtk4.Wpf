using System;
using System.Collections.Generic;

namespace Microsoft.UI.Composition;

/// <summary>Trims the outline a shape strokes to the part <c>TrimStart</c>, <c>TrimEnd</c> and <c>TrimOffset</c> name.</summary>
static partial class CompositionRenderer
{
	/// <summary>One figure of a flattened path: its points, and whether the last joins back to the first.</summary>
	sealed class Polyline
	{
		public readonly List<(double X, double Y)> Points = new List<(double X, double Y)>();

		public bool Closed;
	}

	/// <summary>
	/// Replaces the current path of <paramref name="cr"/> by the part of it between the trim fractions of its length
	/// (the figures one after the other, a closed figure going back to its start). The window starts at
	/// <c>TrimStart + TrimOffset</c> and is as long as <c>TrimEnd - TrimStart</c>; it wraps past the end to the start.
	/// The defaults (0, 1, 0) leave the path alone. The fill is not trimmed, only the stroke.
	/// </summary>
	static void ApplyTrim(Cairo.Context cr, CompositionGeometry geometry)
	{
		float start = geometry.TrimStart, end = geometry.TrimEnd, offset = geometry.TrimOffset;
		double span = Math.Abs(end - start);
		if (span >= 1 || double.IsNaN(span) || (start == 0 && end == 1))
			return;
		double from = Math.Min(start, end) + offset;
		from -= Math.Floor(from);
		var figures = ReadFlat(cr);
		double total = 0;
		foreach (var figure in figures)
			total += Length(figure);
		cr.NewPath();
		if (total <= 0 || span <= 0)
			return;
		double to = from + span;
		if (to <= 1)
		{
			Emit(cr, figures, total, from, to);
		}
		else
		{
			Emit(cr, figures, total, from, 1);
			Emit(cr, figures, total, 0, to - 1);
		}
	}

	static List<Polyline> ReadFlat(Cairo.Context cr)
	{
		var figures = new List<Polyline>();
		Polyline? figure = null;
		using var path = cr.CopyPathFlat();
		var data = path.Data;
		for (int i = 0; i < path.NumData; i += Math.Max(1, data[i].Header.Length))
		{
			switch (data[i].Header.Type)
			{
				case Cairo.PathDataType.MoveTo:
					figure = new Polyline();
					figure.Points.Add((data[i + 1].Point.X, data[i + 1].Point.Y));
					figures.Add(figure);
					break;
				case Cairo.PathDataType.LineTo:
					figure?.Points.Add((data[i + 1].Point.X, data[i + 1].Point.Y));
					break;
				case Cairo.PathDataType.ClosePath:
					if (figure != null)
						figure.Closed = true;
					break;
			}
		}
		return figures;
	}

	static double Length(Polyline figure)
	{
		double length = 0;
		for (int i = 1; i < figure.Points.Count; i++)
			length += Distance(figure.Points[i - 1], figure.Points[i]);
		if (figure.Closed && figure.Points.Count > 1)
			length += Distance(figure.Points[figure.Points.Count - 1], figure.Points[0]);
		return length;
	}

	static double Distance((double X, double Y) a, (double X, double Y) b) =>
		Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));

	/// <summary>Appends the pieces of the figures that lie between the fractions <paramref name="a"/> and <paramref name="b"/>.</summary>
	static void Emit(Cairo.Context cr, List<Polyline> figures, double total, double a, double b)
	{
		double lo = a * total, hi = b * total, walked = 0;
		foreach (var figure in figures)
		{
			var points = new List<(double X, double Y)>(figure.Points);
			if (figure.Closed && points.Count > 1)
				points.Add(points[0]);
			bool open = false;
			for (int i = 1; i < points.Count; i++)
			{
				var p = points[i - 1];
				var q = points[i];
				double length = Distance(p, q);
				double segmentStart = walked, segmentEnd = walked + length;
				walked = segmentEnd;
				if (length <= 0 || segmentEnd < lo || segmentStart > hi)
				{
					open = false;
					continue;
				}
				double t0 = Math.Max(0, (lo - segmentStart) / length), t1 = Math.Min(1, (hi - segmentStart) / length);
				var from = (p.X + (q.X - p.X) * t0, p.Y + (q.Y - p.Y) * t0);
				var to = (p.X + (q.X - p.X) * t1, p.Y + (q.Y - p.Y) * t1);
				if (!open || t0 > 0)
					cr.MoveTo(from.Item1, from.Item2);
				cr.LineTo(to.Item1, to.Item2);
				open = t1 >= 1;
			}
		}
	}
}
