namespace System.Windows.Controls;

public partial class DataGrid
{
	internal const string LastColumnClass = "wpf-datagrid-last-column";
	internal const string LastRowClass = "wpf-datagrid-last-row";

	// The share of its last pixel the final vertical (x) and horizontal (y) grid line keeps, 1 when whole.
	double _lastColumnCoverage = 1;
	double _lastRowCoverage = 1;

	// The fonts that decide the text widths reach the labels only once the grid sits in its window, so the columns
	// are fitted again then, and whenever the grid is resized or rebuilt while shown.
	void RefitColumns()
	{
		if (_grid == null || !_grid.IsMapped) return;
		ApplyColumnWidths();
		UpdateLastLineCoverage();
	}

	/// <inheritdoc/>
	protected internal override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
	{
		base.OnRenderSizeChanged(sizeInfo);
		UpdateLastLineCoverage();
	}

	// WPF clips the scrolled content at its unrounded size: when that is also the end of the view the last pixel
	// of the final grid line (the one that rounds up) is only partly covered. A view wider or taller than the
	// content shows whole lines. A GTK column or row is whole pixels, so the line gets the share as its alpha.
	internal double LastColumnCoverage => _lastColumnCoverage;

	internal double LastRowCoverage => _lastRowCoverage;

	void UpdateLastLineCoverage()
	{
		if (_grid == null || !_grid.IsMapped) return;
		bool slackX = _grid.GetChildAt(_builtColumns.Count, 0) is { } filler
			&& filler.ComputeBounds(filler, out var bounds) && bounds.Width > 0.5;
		bool slackY = _scroll != null && _grid.ComputeBounds(_grid, out var body)
			&& _scroll.Vadjustment.PageSize - body.Height > 0.5;
		double x = slackX ? 1 : EndCoverage(FractionalContentWidth);
		double y = slackY ? 1 : EndCoverage(FractionalRowsHeight);
		if (x == _lastColumnCoverage && y == _lastRowCoverage) return;
		_lastColumnCoverage = x;
		_lastRowCoverage = y;
		UpdateChrome();
	}

	// New widgets have no allocation yet, so whether the filler has room (and the grid is taller than its rows) is only
	// known once GTK has laid the rebuilt grid out, a frame or two later: measure again on the next few frames.
	void UpdateLastLineCoverageAfterLayout()
	{
		if (_grid == null) return;
		int ticks = 0;
		_grid.AddTickCallback((w, clock) =>
		{
			UpdateLastLineCoverage();
			return ++ticks < 10;
		});
	}

	// A content end that rounds up leaves its last pixel covered by the fraction; one that rounds down (or is whole)
	// ends past the line.
	static double EndCoverage(double extent)
	{
		if (double.IsNaN(extent)) return 1;
		double fraction = extent - Math.Floor(extent);
		return fraction >= 0.5 ? fraction : 1;
	}

	// The last column's right line and the last row's bottom line, thinner by their coverage. Where they meet the
	// corner pixel keeps the product of the two, as WPF clips it in both axes (a CSS border corner would show
	// only one of them), so that cell draws its two lines as backgrounds that stop short of the corner pixel.
	void AppendLastLines(System.Text.StringBuilder css, bool vertical, bool horizontal, string rowBackground)
	{
		bool right = vertical && _lastColumnCoverage < 1;
		bool bottom = horizontal && _lastRowCoverage < 1;
		string cell = $".{CellClass}";
		string rightColor = LineColor(VerticalGridLinesBrush, _lastColumnCoverage);
		string bottomColor = LineColor(HorizontalGridLinesBrush, _lastRowCoverage);
		if (right) css.Append($"{cell}.{LastColumnClass} {{ border-right-color: {rightColor}; }}\n");
		if (bottom) css.Append($"{cell}.{LastRowClass} {{ border-bottom-color: {bottomColor}; }}\n");
		if (!(right || bottom) || !vertical || !horizontal || rowBackground.Contains("background-image")) return;
		string corner = LineColor(VerticalGridLinesBrush, _lastColumnCoverage * _lastRowCoverage);
		css.Append($"{cell}.{LastColumnClass}.{LastRowClass} {{ border-right-color: transparent; "
			+ $"border-bottom-color: transparent; background-origin: border-box; background-repeat: no-repeat; "
			+ $"background-image: linear-gradient({corner}, {corner}), "
			+ $"linear-gradient(to top, transparent 1px, {rightColor} 1px), "
			+ $"linear-gradient(to left, transparent 1px, {bottomColor} 1px); "
			+ "background-size: 1px 1px, 1px 100%, 100% 1px; "
			+ "background-position: right bottom, right top, left bottom; }\n");
	}
}
