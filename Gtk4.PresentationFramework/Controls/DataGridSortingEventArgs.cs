namespace System.Windows.Controls;

/// <summary>Event data for events that concern one <see cref="DataGridColumn"/>.</summary>
public class DataGridColumnEventArgs : EventArgs
{
	/// <summary>Creates the event data for <paramref name="column"/>.</summary>
	public DataGridColumnEventArgs(DataGridColumn column)
	{
		Column = column ?? throw new ArgumentNullException(nameof(column));
	}

	/// <summary>Gets the column the event concerns.</summary>
	public DataGridColumn Column { get; }
}

/// <summary>Event data for <see cref="DataGrid.Sorting"/>.</summary>
public class DataGridSortingEventArgs : DataGridColumnEventArgs
{
	/// <summary>Creates the event data for <paramref name="column"/>.</summary>
	public DataGridSortingEventArgs(DataGridColumn column) : base(column)
	{
	}

	/// <summary>Gets or sets whether a handler has replaced the default sort.</summary>
	public bool Handled { get; set; }
}

/// <summary>Represents the method that handles <see cref="DataGrid.Sorting"/>.</summary>
public delegate void DataGridSortingEventHandler(object? sender, DataGridSortingEventArgs e);
