using System.Linq;
using System.Text;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Specifies which grid lines a <see cref="DataGrid"/> draws.</summary>
public enum DataGridGridLinesVisibility
{
	/// <summary>Both horizontal and vertical lines.</summary>
	All,
	/// <summary>Horizontal lines only.</summary>
	Horizontal,
	/// <summary>No lines.</summary>
	None,
	/// <summary>Vertical lines only.</summary>
	Vertical,
}

/// <summary>
/// The default look of WPF's DataGrid (its Aero2 theme, as measured on Windows): a light gray body with a
/// blue-gray border, white gradient column headers with light separators, white rows with black grid lines and a
/// narrow row-header gutter. <see cref="Control.Background"/>, <see cref="Control.BorderBrush"/>,
/// <see cref="GridLinesVisibility"/>, the grid-line brushes and <see cref="RowBackground"/> drive it; an explicit
/// Background or BorderBrush still wins through the element's own appearance CSS (a higher priority).
/// </summary>
public partial class DataGrid
{
	/// <summary>Identifies <see cref="GridLinesVisibility"/>. Default All.</summary>
	public static readonly DependencyProperty GridLinesVisibilityProperty = DependencyProperty.Register(
		nameof(GridLinesVisibility), typeof(DataGridGridLinesVisibility), typeof(DataGrid),
		new FrameworkPropertyMetadata(DataGridGridLinesVisibility.All, OnChromeChanged));

	/// <summary>Identifies <see cref="HorizontalGridLinesBrush"/>. Default black.</summary>
	public static readonly DependencyProperty HorizontalGridLinesBrushProperty = DependencyProperty.Register(
		nameof(HorizontalGridLinesBrush), typeof(Brush), typeof(DataGrid),
		new FrameworkPropertyMetadata(Brushes.Black, OnChromeChanged));

	/// <summary>Identifies <see cref="VerticalGridLinesBrush"/>. Default black.</summary>
	public static readonly DependencyProperty VerticalGridLinesBrushProperty = DependencyProperty.Register(
		nameof(VerticalGridLinesBrush), typeof(Brush), typeof(DataGrid),
		new FrameworkPropertyMetadata(Brushes.Black, OnChromeChanged));

	/// <summary>Identifies <see cref="RowBackground"/>. Default null (rows are white).</summary>
	public static readonly DependencyProperty RowBackgroundProperty = DependencyProperty.Register(
		nameof(RowBackground), typeof(Brush), typeof(DataGrid),
		new FrameworkPropertyMetadata(null, OnChromeChanged));

	/// <summary>Gets or sets which grid lines are drawn.</summary>
	public DataGridGridLinesVisibility GridLinesVisibility
	{
		get => (DataGridGridLinesVisibility)GetValue(GridLinesVisibilityProperty)!;
		set => SetValue(GridLinesVisibilityProperty, value);
	}

	/// <summary>Gets or sets the brush of the lines between rows.</summary>
	public Brush? HorizontalGridLinesBrush
	{
		get => (Brush?)GetValue(HorizontalGridLinesBrushProperty);
		set => SetValue(HorizontalGridLinesBrushProperty, value);
	}

	/// <summary>Gets or sets the brush of the lines between columns.</summary>
	public Brush? VerticalGridLinesBrush
	{
		get => (Brush?)GetValue(VerticalGridLinesBrushProperty);
		set => SetValue(VerticalGridLinesBrushProperty, value);
	}

	/// <summary>Gets or sets the background of the rows (white when null, as WPF's theme draws them).</summary>
	public Brush? RowBackground
	{
		get => (Brush?)GetValue(RowBackgroundProperty);
		set => SetValue(RowBackgroundProperty, value);
	}

	internal const string ChromeClass = "wpf-datagrid";
	internal const string HeaderClass = "wpf-datagrid-header";
	internal const string CellClass = "wpf-datagrid-cell";
	internal const string HeaderFillerClass = "wpf-datagrid-header-filler";
	internal const string HeaderFillerOnlyClass = "wpf-datagrid-header-filler-only";
	internal const string HeaderFillerPlainClass = "wpf-datagrid-header-filler-plain";
	internal const string CellFillerClass = "wpf-datagrid-cell-filler";
	internal const string BodyClass = "wpf-datagrid-body";
	internal const string RowHeaderClass = "wpf-datagrid-row-header";
	internal const string LastRowHeaderClass = "wpf-datagrid-row-header-last";
	internal const string CornerClass = "wpf-datagrid-corner";

	// Below the element appearance CSS (600), above the theme.
	const uint ChromePriority = 590;

	Gtk.CssProvider? _chrome;

	/// <summary>The chrome CSS last loaded; for tests.</summary>
	internal string ChromeCss { get; private set; } = string.Empty;

	static void OnChromeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((DataGrid)d).UpdateChrome();

	// One provider per grid, added to each widget it styles: a GTK 4 widget's own provider does not reach its
	// children, so the scroll window, the body, every header and every cell carry it.
	void AttachChrome(Gtk.Widget widget, string cssClass)
	{
		if (_chrome == null)
		{
			_chrome = new Gtk.CssProvider();
			UpdateChrome();
		}
		// Cells are reused across rebuilds; the class marks a widget that already carries the provider.
		if (widget.HasCssClass(cssClass)) return;
		widget.AddCssClass(cssClass);
		widget.StyleContext.AddProvider(_chrome, ChromePriority);
	}

	// The brush a cell, header or sorted header paints under its text (the chrome CSS above, as WPF brushes), for
	// the ClearType backdrop; null for a part whose paint is not a plain gradient.
	internal Brush? TextBackdropBrush(string part, Gtk.StateFlags state = Gtk.StateFlags.Normal)
	{
		if (part == CellClass) return RowBackground ?? Brushes.White;
		if (part == SelectedActiveClass) return SystemColors.HighlightBrush;
		if (part == SelectedClass) return SystemColors.InactiveSelectionHighlightBrush;
		// A header's state flags follow the :hover and :active rules above (pressed wins).
		int s = (state & Gtk.StateFlags.Active) != 0 ? 2 : (state & Gtk.StateFlags.Prelight) != 0 ? 1 : 0;
		if (part == HeaderClass)
			return _headerBackdrop[s] ??= s switch
			{
				2 => VerticalGradient("DAECFC", "DAECFC", "C4E0FC", "BBD9F6"),
				1 => VerticalGradient("EBF4FC", "EBF4FC", "DCECFC", "D3E6F8"),
				_ => VerticalGradient("FFFFFF", "FFFFFF", "F7F8FA", "F2F3F5"),
			};
		if (part == SortedHeaderClass)
			return _sortedHeaderBackdrop[s] ??= s switch
			{
				2 => VerticalGradient("CDE8F6", "CDE8F6", "B9DEF1", "B0D8EE"),
				1 => VerticalGradient("E4F3FB", "E4F3FB", "D2EAF7", "C9E5F4"),
				_ => VerticalGradient("F2F9FC", "F2F9FC", "E1F1F9", "D8ECF6"),
			};
		return null;
	}

	readonly Brush?[] _headerBackdrop = new Brush?[3], _sortedHeaderBackdrop = new Brush?[3];

	static Brush VerticalGradient(string top, string step1, string step2, string bottom)
	{
		Color C(string hex) => Color.FromRgb(Convert.ToByte(hex.Substring(0, 2), 16), Convert.ToByte(hex.Substring(2, 2), 16),
			Convert.ToByte(hex.Substring(4, 2), 16));
		return new LinearGradientBrush(new GradientStopCollection
		{
			new GradientStop(C(top), 0), new GradientStop(C(step1), 0.4091), new GradientStop(C(step2), 0.4091),
			new GradientStop(C(bottom), 1),
		}, new Point(0, 0), new Point(0, 1));
	}

	void UpdateChrome()
	{
		if (_chrome == null) return;
		string css = BuildChromeCss();
		if (css == ChromeCss) return;
		ChromeCss = css;
		_chrome.LoadFromData(css);
	}

	internal string BuildChromeCss()
	{
		var lines = GridLinesVisibility;
		bool horizontal = lines is DataGridGridLinesVisibility.All or DataGridGridLinesVisibility.Horizontal;
		bool vertical = lines is DataGridGridLinesVisibility.All or DataGridGridLinesVisibility.Vertical;
		string rowBackground = BrushCss.Background(RowBackground);
		if (rowBackground.Length == 0) rowBackground = "background-color: #FFFFFF;";
		var css = new StringBuilder();
		css.Append($".{ChromeClass} {{ background-color: #F0F0F0; border: 1px solid #688CAF; }}\n");
		css.Append($".{BodyClass} {{ background-color: transparent; }}\n");
		// A row header is 5 px of light gradient closed by a separator line; its first and last pixel rows are
		// themselves a horizontal gradient (WPF's DataGridHeaderBorder). The stops sit on the pixel centres, as
		// measured: body 255,255,250,245,244 and lines F1F1F1..DFE0E2 across the 5 px. The corner above the
		// headers is a flat cell without the line.
		css.Append($".{RowHeaderClass} {{ min-width: 5px; padding: 0; background-image: {RowHeaderLine}, "
			+ $"{RowHeaderLine}, {RowHeaderBody}; background-size: 100% 1px, 100% 1px, 100% 100%; "
			+ "background-position: left top, left bottom, left top; background-repeat: no-repeat; "
			+ "border-right: 1px solid #D5D5D5; }\n");
		if (_lastRowCoverage < 1) AppendLastRowHeader(css);
		css.Append($".{CornerClass} {{ min-width: 6px; padding: 0; background-color: #F0F0F0; }}\n");
		// The header gradient between 1 px separator stripes: its right one sits on the cell grid line and its left one
		// on the first pixel of the next column, so adjacent headers show WPF's 2 px separator over the grid line and
		// the first header's left stripe is the line after the corner (or inside the border when there is none).
		css.Append($".{HeaderClass} {{ background-image: {HeaderSeparatorGradient}, {HeaderSeparatorGradient}, "
			+ $"{HeaderGradient}; background-size: 1px 100%, 1px 100%, 100% 100%; "
			+ "background-position: left top, right top, left top; "
			+ "background-repeat: no-repeat; border-bottom: 1px solid #D5D5D5; padding: 4px 5px 2px 5px; "
			+ "min-height: 17px; }\n");
		// The filler is a header too: its DataGridHeaderBorder draws the right stripe; the left one is the previous
		// header's right stripe on the grid line.
		css.Append($".{HeaderFillerClass} {{ background-image: {HeaderSeparatorGradient}, {HeaderGradient}; "
			+ "background-size: 1px 100%, 100% 100%; background-position: right top, left top; "
			+ "background-repeat: no-repeat; padding: 4px 0 2px; min-height: 4px; min-width: 0; }\n");
		// While the grid has rows the filler draws no separator stripe (measured in WPF with a trailing Hidden or
		// Collapsed column and without: only a grid with no rows shows it).
		css.Append($".{HeaderFillerPlainClass} {{ background-image: {HeaderGradient}; background-size: 100% 100%; "
			+ "background-position: left top; }\n");
		// With no columns the filler is the only header: it draws its left stripe too, inside the border.
		css.Append($".{HeaderFillerOnlyClass} {{ background-image: {HeaderSeparatorGradient}, "
			+ $"{HeaderSeparatorGradient}, {HeaderGradient}; background-size: 1px 100%, 1px 100%, 100% 100%; "
			+ "background-position: right top, left top, left top; }\n");
		css.Append($".{SortedHeaderClass} {{ background-image: {SortedHeaderGradient}; background-size: 100% 100%; "
			+ "border-left: 1px solid #96D9F9; border-right: 1px solid #96D9F9; border-bottom-color: #96D9F9; "
			+ "padding: 4px 4px 2px 4px; }\n");
		// IsMouseOver and IsPressed of DataGridHeaderBorder: the header gradient turns blue. Equal specificity, so the
		// later rule wins: pressed over hover, the sorted ones over the plain ones. The filler has no such state.
		string stripes = $"{HeaderSeparatorGradient}, {HeaderSeparatorGradient}";
		css.Append($".{HeaderClass}:not(.{HeaderFillerClass}):hover {{ background-image: {stripes}, "
			+ $"{HeaderHoverGradient}; }}\n");
		css.Append($".{HeaderClass}:not(.{HeaderFillerClass}):active {{ background-image: {stripes}, "
			+ $"{HeaderPressedGradient}; }}\n");
		css.Append($".{HeaderClass}.{SortedHeaderClass}:hover {{ background-image: {SortedHeaderHoverGradient}; }}\n");
		css.Append($".{HeaderClass}.{SortedHeaderClass}:active {{ background-image: {SortedHeaderPressedGradient}; }}\n");
		// A cell has WPF's 1 px transparent border and its text block a 2 px margin: 3 px on each side, the right
		// one beside the grid line.
		css.Append($".{CellClass} {{ {rowBackground} padding: 1px 3px; ");
		css.Append(vertical
			? $"border-right: 1px solid {LineColor(VerticalGridLinesBrush)}; " : "border-right: none; ");
		css.Append(horizontal
			? $"border-bottom: 1px solid {LineColor(HorizontalGridLinesBrush)}; " : "border-bottom: none; ");
		css.Append("}\n");
		AppendLastLines(css, vertical, horizontal, rowBackground);
		AppendSelection(css);
		css.Append($".{CellFillerClass} {{ padding: 0; min-width: 0; min-height: 0; border-right: none; }}\n");
		return css.ToString();
	}

	// DataGridHeaderBorder's gradients: two parts with a hard step at offset 0.4091 over the header's box.
	const string HeaderGradient =
		"linear-gradient(to bottom, #FFFFFF 0%, #FFFFFF calc(40.91% - 0.5px), #F7F8FA calc(40.91% + 0.5px), #F2F3F5 100%)";
	const string SortedHeaderGradient =
		"linear-gradient(to bottom, #F2F9FC 0%, #F2F9FC calc(40.91% - 0.5px), #E1F1F9 calc(40.91% + 0.5px), #D8ECF6 100%)";
	// Hovered and pressed headers (approximations of Aero2's DataGridHeaderBorder: light blue, darker when pressed).
	const string HeaderHoverGradient =
		"linear-gradient(to bottom, #EBF4FC 0%, #EBF4FC calc(40.91% - 0.5px), #DCECFC calc(40.91% + 0.5px), #D3E6F8 100%)";
	const string HeaderPressedGradient =
		"linear-gradient(to bottom, #DAECFC 0%, #DAECFC calc(40.91% - 0.5px), #C4E0FC calc(40.91% + 0.5px), #BBD9F6 100%)";
	const string SortedHeaderHoverGradient =
		"linear-gradient(to bottom, #E4F3FB 0%, #E4F3FB calc(40.91% - 0.5px), #D2EAF7 calc(40.91% + 0.5px), #C9E5F4 100%)";
	const string SortedHeaderPressedGradient =
		"linear-gradient(to bottom, #CDE8F6 0%, #CDE8F6 calc(40.91% - 0.5px), #B9DEF1 calc(40.91% + 0.5px), #B0D8EE 100%)";
	const string RowHeaderBody = "linear-gradient(to right, #FFFFFF, #FFFFFF 30%, #FAFAFC 50%, #F5F6F8 70%, #F4F5F7 90%)";
	const string RowHeaderLine =
		"linear-gradient(to right, #F1F1F1 10%, #EEEEEF 30%, #E7E8EA 50%, #E3E4E6 70%, #DFE0E2 90%)";
	const string HeaderSeparatorGradient =
		"linear-gradient(to bottom, #F2F2F2 0%, #F0F0F0 calc(40.91% - 0.5px), #E8E9EB calc(40.91% + 0.5px), #DEDFE1 100%)";

	// The last row header's bottom pixel row is clipped by WPF like the cells' bottom line: each of its colors, and
	// the separator's last pixel, is the share the row keeps over the grid's #F0F0F0 background. The separator
	// is a border image so that its last pixel can differ from the rest.
	void AppendLastRowHeader(StringBuilder css)
	{
		double share = _lastRowCoverage;
		string line = "linear-gradient(to right, " + string.Join(", ", RowHeaderLineStops.Select(
			(s, i) => $"{Over(s, share)} {10 + 20 * i}%")) + ")";
		string edge = $"linear-gradient(to bottom, #D5D5D5 calc(100% - 1px), {Over("D5D5D5", share)} calc(100% - 1px))";
		css.Append($".{RowHeaderClass}.{LastRowHeaderClass} {{ background-image: {RowHeaderLine}, {line}, "
			+ $"{RowHeaderBody}; border-image: {edge} 0 1 0 0 / 0 1px 0 0 stretch; }}\n");
	}

	static readonly string[] RowHeaderLineStops = { "F1F1F1", "EEEEEF", "E7E8EA", "E3E4E6", "DFE0E2" };

	// A hex color drawn with the given share over #F0F0F0.
	static string Over(string hex, double share)
	{
		string result = "#";
		for (int i = 0; i < 6; i += 2)
		{
			int value = Convert.ToInt32(hex.Substring(i, 2), 16);
			result += ((int)Math.Round(value * share + 0xF0 * (1 - share))).ToString("X2");
		}
		return result;
	}

	// A line takes the brush's color (a gradient's first stop); none is transparent.
	static string LineColor(Brush? brush, double coverage = 1) => brush switch
	{
		SolidColorBrush s => BrushCss.Rgba(s.Color, s.Opacity * coverage),
		GradientBrush g when g.GradientStops.Count > 0 =>
			BrushCss.Rgba(g.GradientStops.OrderBy(x => x.Offset).First().Color, g.Opacity * coverage),
		_ => "transparent",
	};
}
