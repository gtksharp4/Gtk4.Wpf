namespace System.Windows.Controls;

/// <summary>The role of a <see cref="GridViewColumnHeader"/>.</summary>
public enum GridViewColumnHeaderRole
{
	/// <summary>The header of a column.</summary>
	Normal,

	/// <summary>The header while it is dragged to reorder the columns.</summary>
	Floating,

	/// <summary>The blank header cell after the last column.</summary>
	Padding,
}
