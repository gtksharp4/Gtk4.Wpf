namespace System.Windows.Controls;

public partial class DataGrid
{
	/// <inheritdoc/>
	protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (_scroll != null && (e.Property == HeightProperty || e.Property == WidthProperty))
			SyncScrollerSizing();
		if (e.Property == HeadersVisibilityProperty)
		{
			UpdateChrome();
			if (_grid != null) RebuildGrid();
		}
	}

	// As WPF's ScrollViewer: without an explicit size the grid asks for the room of all its rows and columns (and
	// scrolls when its parent gives it less); an explicit size is the size of the grid.
	void SyncScrollerSizing()
	{
		if (_scroll == null) return;
		_scroll.PropagateNaturalHeight = double.IsNaN(Height);
		_scroll.PropagateNaturalWidth = double.IsNaN(Width);
	}
}
