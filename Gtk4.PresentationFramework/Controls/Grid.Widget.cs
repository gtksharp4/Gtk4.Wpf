using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Media;

namespace System.Windows.Controls;

// The GTK container of a Grid. GTK ignores star weights, pixel lengths and Min/Max, so the widget measures and
// allocates through the owning Grid, which runs the WPF track algorithm (Grid.Layout.cs SolveTracks) on the
// children's GTK size requests.
public partial class Grid
{
	List<(Gtk.Widget Child, float X, float Y, float W, float H)>? _clips;
	double[]? _gtkColumns;
	double[]? _gtkRows;

	internal void QueueGridResize() => _grid?.QueueResize();

	// How many children overflow their cell and are clipped to it (tests).
	internal int ClippedChildCount => _clips?.Count ?? 0;

	// The GTK layer does not apply a child's Margin to its widget, so the Grid does: the margin is part of the size
	// the child requests and is taken off its cell on allocation, as in WPF.
	static Thickness MarginOf(UIElement child) => (child as FrameworkElement)?.Margin ?? default;

	static double MarginSum(Thickness m, bool horizontal) => horizontal ? m.Left + m.Right : m.Top + m.Bottom;

	// The size a child requests on an axis: its GTK natural (or minimum) size plus its margin; a collapsed child
	// asks for nothing. forSize is the child's cell on the other axis, margin included.
	static double ChildRequest(UIElement child, Gtk.Orientation orientation, int forSize, bool minimum)
	{
		if (!child.HasBackingWidget || !child.Widget.Visible) return 0;
		bool horizontal = orientation == Gtk.Orientation.Horizontal;
		var margin = MarginOf(child);
		if (forSize >= 0) forSize = Math.Max(0, forSize - (int)Math.Round(MarginSum(margin, !horizontal)));
		child.Widget.Measure(orientation, forSize, out int min, out int natural, out _, out _);
		return Math.Max(0, (minimum ? min : natural) + MarginSum(margin, horizontal));
	}

	static double ColumnRequest(UIElement child, bool minimum) =>
		ChildRequest(child, Gtk.Orientation.Horizontal, -1, minimum);

	// A row is measured for the width of the child's cell, as WPF measures a child with its cell, so wrapped text
	// gets its height. A cell narrower than the child's minimum is measured at that minimum.
	double RowRequest(UIElement child, double[] columns, bool minimum)
	{
		if (!child.HasBackingWidget || !child.Widget.Visible) return 0;
		int index = TrackIndex(child, true, columns.Length);
		int span = Math.Min(TrackSpan(child, true), columns.Length - index);
		int width = (int)Math.Round(SumRange(columns, index, span));
		int minWidth = (int)Math.Round(ColumnRequest(child, true));
		return ChildRequest(child, Gtk.Orientation.Vertical, Math.Max(width, minWidth), minimum);
	}

	// GTK measure of the grid: the natural size is the WPF desired size under an infinite constraint; the minimum
	// keeps pixel tracks, star Min and Auto tracks at the children minimum (star and pixel content is clipped).
	internal void GtkMeasure(Gtk.Orientation orientation, int forSize, out int minimum, out int natural)
	{
		bool horizontal = orientation == Gtk.Orientation.Horizontal;
		double[] naturalTracks, minimumTracks;
		if (horizontal)
		{
			naturalTracks = SolveTracks(true, double.PositiveInfinity, c => ColumnRequest(c, false), SharedMode.Live);
			minimumTracks = SolveTracks(true, 0, c => ColumnRequest(c, true), SharedMode.None, true);
		}
		else
		{
			double width = forSize >= 0 ? forSize : double.PositiveInfinity;
			var columns = SolveTracks(true, width, c => ColumnRequest(c, false), SharedMode.Live);
			naturalTracks = SolveTracks(false, double.PositiveInfinity, c => RowRequest(c, columns, false),
				SharedMode.Live);
			minimumTracks = SolveTracks(false, 0, c => RowRequest(c, columns, true), SharedMode.None, true);
		}

		double explicitSize = horizontal ? Width : Height;
		double lo = horizontal ? MinWidth : MinHeight;
		double hi = horizontal ? MaxWidth : MaxHeight;
		double content = SumRange(naturalTracks, 0, naturalTracks.Length);
		double wanted = Math.Max(lo, Math.Min(double.IsNaN(explicitSize) ? content : explicitSize, hi));
		natural = ToRequest(Math.Min(wanted, SlotLimit(horizontal)));
		double least = Math.Max(lo, Math.Min(SumRange(minimumTracks, 0, minimumTracks.Length), hi));
		minimum = Math.Min(ToRequest(least), natural);
	}

	static int ToRequest(double value) =>
		double.IsNaN(value) || value <= 0 ? 0 : (int)Math.Min(Math.Ceiling(value - 1e-6), 100000);

	// Whole-pixel tracks whose boundaries are the rounded running sums, so the sizes add up to the rounded total.
	static double[] RoundTracks(double[] tracks)
	{
		var rounded = new double[tracks.Length];
		double sum = 0, previous = 0;
		for (int i = 0; i < tracks.Length; i++)
		{
			sum += tracks[i];
			double boundary = Math.Round(sum);
			rounded[i] = boundary - previous;
			previous = boundary;
		}
		return rounded;
	}

	// GTK allocate: resolve the tracks from the allocated size and place each child in its cell.
	internal void GtkAllocate(int width, int height)
	{
		var grid = _grid!;
		var columns = RoundTracks(SolveTracks(true, width, c => ColumnRequest(c, false), SharedMode.Live));
		var rows = RoundTracks(SolveTracks(false, height, c => RowRequest(c, columns, false), SharedMode.Live));
		_gtkColumns = columns;
		_gtkRows = rows;
		PublishActualSizes(columns, rows);

		bool rtl = grid.Direction == Gtk.TextDirection.Rtl;
		var columnOffsets = BuildOffsets(columns);
		var rowOffsets = BuildOffsets(rows);
		List<(Gtk.Widget, float, float, float, float)>? clips = null;
		foreach (UIElement child in Children)
		{
			if (!child.HasBackingWidget || !child.Widget.Visible) continue;
			int column = TrackIndex(child, true, columns.Length);
			int row = TrackIndex(child, false, rows.Length);
			double cellW = SumRange(columns, column, Math.Min(TrackSpan(child, true), columns.Length - column));
			double cellH = SumRange(rows, row, Math.Min(TrackSpan(child, false), rows.Length - row));
			double cellX = rtl ? width - columnOffsets[column] - cellW : columnOffsets[column];
			double cellY = rowOffsets[row];
			// Tracks past the grid's own allocation are cut at its edge.
			double clipX = Math.Max(0, cellX), clipY = Math.Max(0, cellY);
			double clipW = Math.Max(0, Math.Min(width, cellX + cellW) - clipX);
			double clipH = Math.Max(0, Math.Min(height, cellY + cellH) - clipY);

			// A child is allocated at least its minimum (GTK warns below it) and clipped to its cell.
			var widget = child.Widget;
			var margin = MarginOf(child);
			widget.Measure(Gtk.Orientation.Horizontal, -1, out int minW, out _, out _, out _);
			int slotW = Math.Max((int)Math.Round(cellW - margin.Left - margin.Right), minW);
			int allocW = ExactSize(child, true, slotW, minW, out double offsetX);
			widget.Measure(Gtk.Orientation.Vertical, allocW, out int minH, out _, out _, out _);
			int slotH = Math.Max((int)Math.Round(cellH - margin.Top - margin.Bottom), minH);
			int allocH = ExactSize(child, false, slotH, minH, out double offsetY);
			double x = rtl
				? cellX + cellW - margin.Left - slotW + (slotW - allocW - offsetX)
				: cellX + margin.Left + offsetX;
			double y = cellY + margin.Top + offsetY;
			var origin = new Graphene.Point().Init((float)x, (float)y);
			widget.Allocate(allocW, allocH, -1, new Gsk.Transform().Translate(origin));
			if (x < clipX - 0.5 || x + allocW > clipX + clipW + 0.5
				|| y < clipY - 0.5 || y + allocH > clipY + clipH + 0.5)
				(clips ??= new()).Add((widget, (float)clipX, (float)clipY, (float)clipW, (float)clipH));
		}
		_clips = clips;
	}

	// WPF arranges a child with an explicit Width/Height (clamped by Min/Max) at exactly that size, placed by its
	// alignment in the slot (Stretch centers it). GTK would give a non-Fill child its natural size, which a
	// widget's own content can push past the size request (a GtkEntry is ~168 px wide for Width="120"), so the
	// exact size is allocated here; never below the widget's minimum, as GTK requires.
	static int ExactSize(UIElement child, bool horizontal, int slot, int minimum, out double offset)
	{
		offset = 0;
		if (child is not FrameworkElement fe) return slot;
		double size = horizontal ? fe.Width : fe.Height;
		if (double.IsNaN(size)) return slot;
		size = horizontal
			? Math.Max(fe.MinWidth, Math.Min(size, fe.MaxWidth))
			: Math.Max(fe.MinHeight, Math.Min(size, fe.MaxHeight));
		int exact = Math.Max((int)Math.Round(size), minimum);
		if (exact >= slot) return slot;
		double slack = slot - exact;
		offset = horizontal
			? fe.HorizontalAlignment switch
			{
				HorizontalAlignment.Left => 0,
				HorizontalAlignment.Right => slack,
				_ => slack / 2,
			}
			: fe.VerticalAlignment switch
			{
				VerticalAlignment.Top => 0,
				VerticalAlignment.Bottom => slack,
				_ => slack / 2,
			};
		return exact;
	}

	// Snapshots the children, each clipped to its cell when it overflows it.
	internal void SnapshotCells(Gtk.Widget grid, Gtk.Snapshot snapshot, Action<Gtk.Snapshot> stock)
	{
		var clips = _clips;
		if (clips == null || clips.Count == 0)
		{
			stock(snapshot);
			return;
		}
		for (var child = grid.FirstChild; child != null; child = child.NextSibling)
		{
			int i = clips.FindIndex(c => ReferenceEquals(c.Child, child));
			if (i < 0)
			{
				grid.SnapshotChild(child, snapshot);
				continue;
			}
			snapshot.PushClip(Graphene.Rect.Alloc().Init(clips[i].X, clips[i].Y, clips[i].W, clips[i].H));
			grid.SnapshotChild(child, snapshot);
			snapshot.Pop();
		}
	}
}

// The GTK container: a Box (so GTK unparents the children on dispose) whose layout manager runs the Grid algorithm.
// It keeps the backdrop snapshot and a Gtk* name, which ElementCssStyle takes for unset.
sealed class GridWidget : Gtk.Box, IBackdrop
{
	readonly Grid _owner;

	internal GridWidget(Grid owner) : base(Gtk.Orientation.Horizontal, 0)
	{
		_owner = owner;
		Name = "GtkBackdropGrid";
		var layout = GridLayoutCallbacks.Create();
		if (layout != null) LayoutManager = layout;
	}

	protected override void OnSnapshot(Gtk.Snapshot snapshot) =>
		BrushPaint.Snapshot(this, snapshot, s => _owner.SnapshotCells(this, s, StockSnapshot));

	void StockSnapshot(Gtk.Snapshot snapshot) => BrushPaint.SnapshotChildrenOnly(this, snapshot);

	internal void Request(Gtk.Orientation orientation, int forSize, out int minimum, out int natural) =>
		_owner.GtkMeasure(orientation, forSize, out minimum, out natural);

	internal void Place(int width, int height) => _owner.GtkAllocate(width, height);
}

/// <summary>
/// Process-lifetime callbacks for <see cref="Gtk.CustomLayout"/> (the technique of Shape's natural layout): GtkSharp
/// releases its native delegate wrappers after the first call, so they are created here, rooted in static fields, and
/// the layout is created through GtkSharp's own native binding. Falls back to null, which keeps the Box layout, if
/// that shape changes.
/// </summary>
static class GridLayoutCallbacks
{
	static readonly object[] _roots = new object[3];
	static readonly Delegate? _create;
	static readonly object[]? _natives;

	static GridLayoutCallbacks()
	{
		try
		{
			var asm = typeof(Gtk.CustomLayout).Assembly;
			const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
				| BindingFlags.NonPublic;
			_create = (Delegate?)typeof(Gtk.CustomLayout).GetField("gtk_custom_layout_new", all)?.GetValue(null);
			Gtk.CustomRequestModeFunc mode = _ => Gtk.SizeRequestMode.HeightForWidth;
			Gtk.CustomMeasureFunc measure = Measure;
			Gtk.CustomAllocateFunc allocate = Allocate;
			var managed = new Delegate[] { mode, measure, allocate };
			var names = new[] { "CustomRequestModeFuncWrapper", "CustomMeasureFuncWrapper", "CustomAllocateFuncWrapper" };
			var natives = new object[3];
			for (int i = 0; i < 3; i++)
			{
				var type = asm.GetType("GtkSharp." + names[i], throwOnError: true)!;
				_roots[i] = Activator.CreateInstance(type, all, null, new object[] { managed[i] }, null)!;
				natives[i] = type.GetField("NativeDelegate", all)!.GetValue(_roots[i])!;
			}
			_natives = natives;
		}
		catch (Exception ex) when (ex is ArgumentException or MissingMemberException or TypeLoadException
			or InvalidOperationException or TargetInvocationException)
		{
			_create = null;
			_natives = null;
		}
	}

	internal static Gtk.CustomLayout? Create()
	{
		if (_create == null || _natives == null) return null;
		var raw = (IntPtr)_create.DynamicInvoke(_natives)!;
		return raw == IntPtr.Zero ? null : new Gtk.CustomLayout(raw);
	}

	static void Measure(Gtk.Widget widget, Gtk.Orientation orientation, int forSize,
		out int minimum, out int natural, out int minimumBaseline, out int naturalBaseline)
	{
		minimum = natural = 0;
		minimumBaseline = naturalBaseline = -1;
		if (widget is GridWidget grid) grid.Request(orientation, forSize, out minimum, out natural);
	}

	static void Allocate(Gtk.Widget widget, int width, int height, int baseline)
	{
		if (widget is GridWidget grid) grid.Place(width, height);
	}
}
