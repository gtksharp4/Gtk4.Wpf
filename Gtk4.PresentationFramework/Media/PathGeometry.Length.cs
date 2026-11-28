using System.Collections.Generic;

namespace System.Windows.Media;

public partial class PathGeometry
{
	// The flattened segments and their total length, rebuilt after any change to this geometry.
	List<(Point From, Point To, double Length)>? _lengthLines;
	double _lengthTotal;
	bool _lengthCacheHooked;

	void EnsureLengthLines()
	{
		if (_lengthLines != null) return;
		if (!_lengthCacheHooked)
		{
			_lengthCacheHooked = true;
			Changed += (_, _) => _lengthLines = null;
		}
		var lines = new List<(Point From, Point To, double Length)>();
		double total = 0;
		foreach (var figure in GetFlattenedPathGeometry().Figures)
		{
			var current = figure.StartPoint;
			var start = current;
			void Add(Point to)
			{
				double length = (to - current).Length;
				if (length > 0)
				{
					lines.Add((current, to, length));
					total += length;
				}
				current = to;
			}
			foreach (var segment in figure.Segments)
				if (segment is LineSegment line) Add(line.Point);
			if (figure.IsClosed) Add(start);
		}
		_lengthTotal = total;
		_lengthLines = lines;
	}

	/// <summary>
	/// The point and unit tangent at <paramref name="progress"/> (0 to 1) of the total length of the flattened
	/// figures; an empty geometry gives the origin and a zero tangent.
	/// </summary>
	internal void GetPointAtFractionLength(double progress, out Point point, out Point tangent)
	{
		EnsureLengthLines();
		var lines = _lengthLines!;
		if (lines.Count == 0)
		{
			point = default;
			tangent = default;
			return;
		}
		double remaining = Math.Min(Math.Max(progress, 0), 1) * _lengthTotal;
		for (int i = 0; i < lines.Count; i++)
		{
			var (from, to, length) = lines[i];
			if (remaining <= length || i == lines.Count - 1)
			{
				double f = Math.Min(remaining / length, 1);
				point = new Point(from.X + (to.X - from.X) * f, from.Y + (to.Y - from.Y) * f);
				tangent = new Point((to.X - from.X) / length, (to.Y - from.Y) / length);
				return;
			}
			remaining -= length;
		}
		point = lines[lines.Count - 1].To;
		tangent = default;
	}
}
