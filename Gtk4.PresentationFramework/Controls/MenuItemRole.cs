namespace System.Windows.Controls;

/// <summary>Defines the role of a <see cref="MenuItem"/>, which selects its template in the Fluent style.</summary>
public enum MenuItemRole
{
	/// <summary>A top-level menu item that has no sub-items.</summary>
	TopLevelItem,
	/// <summary>A top-level menu item that has sub-items.</summary>
	TopLevelHeader,
	/// <summary>A sub-menu item that has no sub-items.</summary>
	SubmenuItem,
	/// <summary>A sub-menu item that has sub-items.</summary>
	SubmenuHeader,
}
