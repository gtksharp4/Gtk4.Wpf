using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// RowSpacing and ColumnSpacing. The WPF grid has no cell spacing, so while a spacing is above zero the peer gets a
/// fixed-size spacer track between every two definitions and the placement of the children is mapped onto the
/// interleaved tracks (index i becomes 2i, a span of n becomes 2n-1). Spacing is subtracted before the stars share
/// the rest, as in WinUI, and a spanning child covers the spacing it crosses.
/// </summary>
public partial class Grid
{
	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == RowSpacingProperty)
		{
			RebuildRows();
			PlaceChildren();
		}
		else if (dp == ColumnSpacingProperty)
		{
			RebuildColumns();
			PlaceChildren();
		}
		else if (dp == BorderBrushProperty || dp == BorderThicknessProperty || dp == CornerRadiusProperty)
			OnBorderChanged(dp);
		else if (dp == PaddingProperty)
			OnPaddingChanged();
	}

	internal override void OnChildrenChanged() => PlaceChildren();

	bool RowsSpaced => RowSpacing > 0;

	bool ColumnsSpaced => ColumnSpacing > 0;

	void RebuildRows()
	{
		var rows = ((WpfC.Grid)Peer).RowDefinitions;
		rows.Clear();
		if (RowsPadded)
			rows.Add(new WpfC.RowDefinition { Height = new Wpf.GridLength(Inset.Top) });
		if (RowDefinitions.Count == 0 && RowsPadded)
			rows.Add(new WpfC.RowDefinition());
		for (int i = 0; i < RowDefinitions.Count; i++)
		{
			if (i > 0 && RowsSpaced)
				rows.Add(new WpfC.RowDefinition { Height = new Wpf.GridLength(RowSpacing) });
			rows.Add(RowDefinitions[i].Peer);
		}
		if (RowsPadded)
			rows.Add(new WpfC.RowDefinition { Height = new Wpf.GridLength(Inset.Bottom) });
		Peer.InvalidateMeasure();
	}

	void RebuildColumns()
	{
		var columns = ((WpfC.Grid)Peer).ColumnDefinitions;
		columns.Clear();
		if (ColumnsPadded)
			columns.Add(new WpfC.ColumnDefinition { Width = new Wpf.GridLength(Inset.Left) });
		if (ColumnDefinitions.Count == 0 && ColumnsPadded)
			columns.Add(new WpfC.ColumnDefinition());
		for (int i = 0; i < ColumnDefinitions.Count; i++)
		{
			if (i > 0 && ColumnsSpaced)
				columns.Add(new WpfC.ColumnDefinition { Width = new Wpf.GridLength(ColumnSpacing) });
			columns.Add(ColumnDefinitions[i].Peer);
		}
		if (ColumnsPadded)
			columns.Add(new WpfC.ColumnDefinition { Width = new Wpf.GridLength(Inset.Right) });
		Peer.InvalidateMeasure();
	}

	void PlaceChildren()
	{
		foreach (var child in Children)
			Place(child, this);
	}

	static void Place(DependencyObject d)
	{
		if (d is UIElement element)
			Place(element, (element as FrameworkElement)?.ParentCore as Grid);
	}

	static void Place(UIElement element, Grid? grid)
	{
		bool rows = grid?.RowsSpaced == true;
		bool columns = grid?.ColumnsSpaced == true;
		int row = (int)element.GetValue(RowProperty);
		int column = (int)element.GetValue(ColumnProperty);
		int rowSpan = (int)element.GetValue(RowSpanProperty);
		int columnSpan = (int)element.GetValue(ColumnSpanProperty);
		if (grid?.RowsPadded == true)
		{
			int rowCount = global::System.Math.Max(1, grid.RowDefinitions.Count);
			row = global::System.Math.Min(global::System.Math.Max(row, 0), rowCount - 1);
			rowSpan = global::System.Math.Min(global::System.Math.Max(rowSpan, 1), rowCount - row);
		}
		if (grid?.ColumnsPadded == true)
		{
			int columnCount = global::System.Math.Max(1, grid.ColumnDefinitions.Count);
			column = global::System.Math.Min(global::System.Math.Max(column, 0), columnCount - 1);
			columnSpan = global::System.Math.Min(global::System.Math.Max(columnSpan, 1), columnCount - column);
		}
		var peer = element.Peer;
		int rowOffset = grid?.RowsPadded == true ? 1 : 0;
		int columnOffset = grid?.ColumnsPadded == true ? 1 : 0;
		WpfC.Grid.SetRow(peer, rowOffset + (rows ? row * 2 : row));
		WpfC.Grid.SetColumn(peer, columnOffset + (columns ? column * 2 : column));
		WpfC.Grid.SetRowSpan(peer, rows ? rowSpan * 2 - 1 : rowSpan);
		WpfC.Grid.SetColumnSpan(peer, columns ? columnSpan * 2 - 1 : columnSpan);
	}
}
