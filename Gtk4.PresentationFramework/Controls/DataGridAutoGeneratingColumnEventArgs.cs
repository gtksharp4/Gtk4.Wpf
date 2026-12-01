namespace System.Windows.Controls;

/// <summary>
/// Data for <see cref="DataGrid.AutoGeneratingColumn"/>: the generated column, which a handler can replace or cancel.
/// </summary>
public class DataGridAutoGeneratingColumnEventArgs : EventArgs
{
	DataGridColumn _column;

	/// <summary>Creates the event data for a column generated for <paramref name="propertyName"/>.</summary>
	public DataGridAutoGeneratingColumnEventArgs(string propertyName, Type propertyType, DataGridColumn column)
		: this(column, propertyName, propertyType, null)
	{
	}

	internal DataGridAutoGeneratingColumnEventArgs(
		DataGridColumn column, string propertyName, Type propertyType, object? propertyDescriptor)
	{
		_column = column ?? throw new ArgumentNullException(nameof(column));
		PropertyName = propertyName;
		PropertyType = propertyType;
		PropertyDescriptor = propertyDescriptor;
	}

	/// <summary>Gets or sets the column that will be added; must not be null.</summary>
	public DataGridColumn Column
	{
		get => _column;
		set => _column = value ?? throw new ArgumentNullException(nameof(value));
	}

	/// <summary>Gets the name of the property the column shows.</summary>
	public string PropertyName { get; }

	/// <summary>Gets the type of the property the column shows.</summary>
	public Type PropertyType { get; }

	/// <summary>
	/// Gets the descriptor of the property: a <see cref="System.ComponentModel.PropertyDescriptor"/> (also for the
	/// rows of a <c>DataView</c>), or null when the event data was built by hand.
	/// </summary>
	public object? PropertyDescriptor { get; }

	/// <summary>Gets or sets whether the column is not added.</summary>
	public bool Cancel { get; set; }
}
