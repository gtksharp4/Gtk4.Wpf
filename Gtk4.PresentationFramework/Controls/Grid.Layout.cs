using System;
using System.Collections.Generic;

namespace System.Windows.Controls;

public partial class Grid
{
	/// <summary>
	/// WPF Grid measure: resolve Auto columns/rows by child natural sizes,
	/// then distribute Star proportionally. Place each child in its cell.
	/// </summary>
	protected override Size MeasureOverride(Size availableSize)
	{
		EnsureSharedScope();
		int colCount = Math.Max(1, ColumnDefinitions.Count);
		int rowCount = Math.Max(1, RowDefinitions.Count);

		double[] colWidths = ResolveColumns(colCount, availableSize.Width);
		double[] rowHeights = ResolveRows(rowCount, availableSize.Height);

		// Auto pass: measure children that occupy Auto columns/rows.
		MeasureAutoChildren(colCount, rowCount, colWidths, rowHeights);

		// Now re-resolve Auto sizes with measured child sizes.
		colWidths = SolveTracks(true, availableSize.Width, c => c.DesiredSize.Width, SharedMode.Managed);
		rowHeights = SolveTracks(false, availableSize.Height, c => c.DesiredSize.Height, SharedMode.Managed);

		// Final measure of all children in their resolved cells.
		foreach (UIElement child in Children)
		{
			var cellSize = GetCellSize(child, colCount, rowCount, colWidths, rowHeights);
			child.Measure(cellSize);
		}

		double totalW = SumFinite(colWidths);
		double totalH = SumFinite(rowHeights);
		return new Size(totalW, totalH);
	}

	/// <summary>WPF Grid arrange: position each child in its computed cell rect.</summary>
	protected override Size ArrangeOverride(Size finalSize)
	{
		EnsureSharedScope();
		int colCount = Math.Max(1, ColumnDefinitions.Count);
		int rowCount = Math.Max(1, RowDefinitions.Count);

		double[] colWidths = SolveTracks(true, finalSize.Width, c => c.DesiredSize.Width, SharedMode.Managed);
		double[] rowHeights = SolveTracks(false, finalSize.Height, c => c.DesiredSize.Height, SharedMode.Managed);

		double[] colOffsets = BuildOffsets(colWidths);
		double[] rowOffsets = BuildOffsets(rowHeights);
		PublishActualSizes(colWidths, rowHeights);

		foreach (UIElement child in Children)
		{
			int col = Math.Max(0, Math.Min(GetColumn(child), colCount - 1));
			int row = Math.Max(0, Math.Min(GetRow(child), rowCount - 1));
			int colSpan = Math.Max(1, Math.Min(GetColumnSpan(child), colCount - col));
			int rowSpan = Math.Max(1, Math.Min(GetRowSpan(child), rowCount - row));

			double x = colOffsets[col];
			double y = rowOffsets[row];
			double w = SumRange(colWidths, col, colSpan);
			double h = SumRange(rowHeights, row, rowSpan);

			child.Arrange(new Rect(x, y, w, h));
		}

		return finalSize;
	}

	// ── Column resolution ───────────────────────────────────────────────────

	double[] ResolveColumns(int colCount, double available)
	{
		double[] widths = new double[colCount];
		if (ColumnDefinitions.Count == 0)
		{
			// Single implicit star column.
			widths[0] = double.IsPositiveInfinity(available) ? 0 : available;
			return widths;
		}
		return ResolveDefinitions(ColumnDefinitions.Count, available,
			i => EffectiveWidth(i),
			i => ColumnDefinitions[i].MinWidth,
			i => ColumnDefinitions[i].MaxWidth,
			widths);
	}

	// ── Row resolution ──────────────────────────────────────────────────────

	double[] ResolveRows(int rowCount, double available)
	{
		double[] heights = new double[rowCount];
		if (RowDefinitions.Count == 0)
		{
			heights[0] = double.IsPositiveInfinity(available) ? 0 : available;
			return heights;
		}
		return ResolveDefinitions(RowDefinitions.Count, available,
			i => EffectiveHeight(i),
			i => RowDefinitions[i].MinHeight,
			i => RowDefinitions[i].MaxHeight,
			heights);
	}


	// ── Core algorithm helpers ──────────────────────────────────────────────

	static double[] ResolveDefinitions(
		int count, double available,
		Func<int, GridLength> getLength,
		Func<int, double> getMin,
		Func<int, double> getMax,
		double[] sizes)
	{
		double usedFixed = 0;
		for (int i = 0; i < count; i++)
		{
			var gl = getLength(i);
			if (gl.IsAbsolute)
			{
				sizes[i] = Math.Max(getMin(i), Math.Min(gl.Value, getMax(i)));
				usedFixed += sizes[i];
			}
			// Auto and Star start at 0; resolved later.
		}
		return sizes;
	}

	/// <summary>
	/// Distribute remaining space to Star columns/rows using WPF's iterative Min/Max
	/// clamping algorithm. Tracks that hit their Min or Max are fixed; remaining space
	/// is redistributed among still-flexible tracks until no new track clamps.
	/// </summary>
	static double[] ResolveStarDistribution(
		double[] sizes, int count, double available,
		Func<int, GridLength> getLength,
		Func<int, double> getMin,
		Func<int, double> getMax)
	{
		if (double.IsPositiveInfinity(available))
		{
			// Under an infinite constraint the caller has sized star tracks as Auto (WPF).
			return sizes;
		}

		// Sum non-star (fixed + auto) used space.
		double usedNonStar = 0;
		for (int i = 0; i < count; i++)
		{
			var gl = getLength(i);
			if (!gl.IsStar) usedNonStar += sizes[i];
		}

		double remaining = Math.Max(0, available - usedNonStar);

		// Iterative WPF star distribution: each pass fixes tracks that hit Min/Max,
		// redistributes the remaining space among still-flexible tracks.
		bool[] clamped = new bool[count];
		bool anyNewClamp = true;
		while (anyNewClamp)
		{
			anyNewClamp = false;
			double flexWeight = 0;
			for (int i = 0; i < count; i++)
			{
				if (!clamped[i] && getLength(i).IsStar)
					flexWeight += getLength(i).Value;
			}

			if (flexWeight <= 0) break;

			// Assign unclamped stars proportionally.
			for (int i = 0; i < count; i++)
			{
				if (clamped[i] || !getLength(i).IsStar) continue;
				double val = remaining * getLength(i).Value / flexWeight;
				double min = getMin(i);
				double max = getMax(i);
				if (val <= min)
				{
					sizes[i] = min;
					remaining -= min;
					clamped[i] = true;
					anyNewClamp = true;
				}
				else if (val >= max)
				{
					sizes[i] = max;
					remaining -= max;
					clamped[i] = true;
					anyNewClamp = true;
				}
				else
				{
					sizes[i] = val; // tentative — will be overwritten next iteration if not clamped
				}
			}
		}

		// Final proportional pass for any remaining flexible tracks.
		{
			double flexWeight = 0;
			for (int i = 0; i < count; i++)
				if (!clamped[i] && getLength(i).IsStar)
					flexWeight += getLength(i).Value;

			if (flexWeight > 0)
			{
				for (int i = 0; i < count; i++)
				{
					if (!clamped[i] && getLength(i).IsStar)
						sizes[i] = remaining * getLength(i).Value / flexWeight;
				}
			}
		}

		return sizes;
	}

	void MeasureAutoChildren(int colCount, int rowCount, double[] colWidths, double[] rowHeights)
	{
		foreach (UIElement child in Children)
		{
			var cellSize = GetCellSize(child, colCount, rowCount, colWidths, rowHeights);
			child.Measure(cellSize);
		}
	}

	enum SharedMode { None, Managed, Live }

	// The track sizes of one axis, shared by the managed Measure/Arrange and the GTK widget. `wanted` is the size a
	// child asks for on the axis (DesiredSize, or a GTK request). Pixel tracks take their value, Auto tracks the
	// largest single-span child (a spanning child's deficit is split over the Auto tracks it spans), and star tracks
	// share the rest by weight; under an infinite constraint a star track sizes as Auto, as in WPF.
	double[] SolveTracks(bool isColumn, double available, Func<UIElement, double> wanted, SharedMode shared,
		bool pixelAsMinimum = false)
	{
		int defCount = isColumn ? ColumnDefinitions.Count : RowDefinitions.Count;
		int count = Math.Max(1, defCount);
		var length = new GridLength[count];
		var min = new double[count];
		var max = new double[count];
		for (int i = 0; i < count; i++)
		{
			length[i] = defCount == 0 ? new GridLength(1.0, GridUnitType.Star)
				: isColumn ? EffectiveWidth(i) : EffectiveHeight(i);
			min[i] = defCount == 0 ? 0 : isColumn ? ColumnDefinitions[i].MinWidth : RowDefinitions[i].MinHeight;
			max[i] = defCount == 0 ? double.PositiveInfinity
				: isColumn ? ColumnDefinitions[i].MaxWidth : RowDefinitions[i].MaxHeight;
		}

		bool infinite = double.IsPositiveInfinity(available);
		var sizes = new double[count];
		var autoLike = new bool[count];
		for (int i = 0; i < count; i++)
		{
			bool minimumOnly = pixelAsMinimum && length[i].IsAbsolute;
			autoLike[i] = length[i].IsAuto || (infinite && length[i].IsStar) || minimumOnly;
			sizes[i] = Math.Max(min[i], Math.Min(length[i].IsAbsolute && !minimumOnly ? length[i].Value : 0, max[i]));
		}

		// Single-span children first, then spanning ones.
		foreach (UIElement child in Children)
		{
			int start = TrackIndex(child, isColumn, count);
			if (TrackSpan(child, isColumn) != 1 || !autoLike[start]) continue;
			sizes[start] = Math.Max(sizes[start], Math.Max(min[start], Math.Min(wanted(child), max[start])));
		}
		foreach (UIElement child in Children)
		{
			int start = TrackIndex(child, isColumn, count);
			int span = TrackSpan(child, isColumn);
			if (span <= 1) continue;
			int end = Math.Min(start + span, count);
			int autos = 0;
			for (int i = start; i < end; i++) if (autoLike[i]) autos++;
			if (autos == 0) continue;
			double deficit = wanted(child) - SumRange(sizes, start, end - start);
			if (deficit <= 0) continue;
			for (int i = start; i < end; i++)
				if (autoLike[i])
					sizes[i] = Math.Max(min[i], Math.Min(sizes[i] + deficit / autos, max[i]));
		}

		// The minimum of a pixel track is its child minimum, never more than its length.
		if (pixelAsMinimum)
			for (int i = 0; i < count; i++)
				if (length[i].IsAbsolute) sizes[i] = Math.Max(min[i], Math.Min(sizes[i], length[i].Value));

		if (shared != SharedMode.None && _scopeElement != null)
		{
			for (int i = 0; i < count && i < defCount; i++)
			{
				var name = GroupName(isColumn ? ColumnDefinitions[i] : RowDefinitions[i]);
				if (name != null)
					sizes[i] = Math.Max(sizes[i], GroupSize(_scopeElement, isColumn, name, shared == SharedMode.Live));
			}
		}

		return ResolveStarDistribution(sizes, count, available, i => length[i], i => min[i], i => max[i]);
	}

	int TrackIndex(UIElement child, bool isColumn, int count) =>
		Math.Max(0, Math.Min(isColumn ? GetColumn(child) : GetRow(child), count - 1));

	int TrackSpan(UIElement child, bool isColumn) => Math.Max(1, isColumn ? GetColumnSpan(child) : GetRowSpan(child));


	Size GetCellSize(UIElement child, int colCount, int rowCount, double[] colWidths, double[] rowHeights)
	{
		int col = Math.Max(0, Math.Min(GetColumn(child), colCount - 1));
		int row = Math.Max(0, Math.Min(GetRow(child), rowCount - 1));
		int colSpan = Math.Max(1, Math.Min(GetColumnSpan(child), colCount - col));
		int rowSpan = Math.Max(1, Math.Min(GetRowSpan(child), rowCount - row));

		double w = SumRange(colWidths, col, colSpan);
		double h = SumRange(rowHeights, row, rowSpan);

		// Infinite for Auto/Star to allow natural size.
		if (w == 0 && colSpan == 1)
		{
			bool isAuto = ColumnDefinitions.Count > col && EffectiveWidth(col).IsAuto;
			bool isStar = ColumnDefinitions.Count == 0 ||
			              (ColumnDefinitions.Count > col && EffectiveWidth(col).IsStar);
			if (isAuto || isStar) w = double.PositiveInfinity;
		}
		if (h == 0 && rowSpan == 1)
		{
			bool isAuto = RowDefinitions.Count > row && EffectiveHeight(row).IsAuto;
			bool isStar = RowDefinitions.Count == 0 ||
			              (RowDefinitions.Count > row && EffectiveHeight(row).IsStar);
			if (isAuto || isStar) h = double.PositiveInfinity;
		}

		return new Size(w, h);
	}

	static double SumRange(double[] arr, int start, int count)
	{
		double sum = 0;
		for (int i = start; i < start + count && i < arr.Length; i++)
			sum += arr[i];
		return sum;
	}

	static double SumFinite(double[] arr)
	{
		double sum = 0;
		foreach (var v in arr) if (!double.IsPositiveInfinity(v)) sum += v;
		return sum;
	}

	static double[] BuildOffsets(double[] sizes)
	{
		var offsets = new double[sizes.Length];
		double pos = 0;
		for (int i = 0; i < sizes.Length; i++)
		{
			offsets[i] = pos;
			pos += sizes[i];
		}
		return offsets;
	}
}