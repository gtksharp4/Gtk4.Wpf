using System.Linq;

namespace System.Windows.Controls;

public partial class MenuItem
{
	/// <summary>Identifies <see cref="StaysOpenOnClick"/>. Default false.</summary>
	public static readonly DependencyProperty StaysOpenOnClickProperty = DependencyProperty.Register(
		nameof(StaysOpenOnClick), typeof(bool), typeof(MenuItem), new FrameworkPropertyMetadata(false));

	/// <summary>
	/// Gets or sets whether clicking the item leaves its menu open. When false (the default), clicking an item
	/// without sub-items closes the submenus above it and the <see cref="ContextMenu"/> it is in.
	/// </summary>
	public bool StaysOpenOnClick
	{
		get => (bool)GetValue(StaysOpenOnClickProperty)!;
		set => SetValue(StaysOpenOnClickProperty, value);
	}

	// After a click on a leaf item: closes the open submenus up to (and including) the enclosing context menu.
	void CloseMenusAfterClick()
	{
		if (StaysOpenOnClick || Items.OfType<MenuItem>().Any()) return;
		for (var parent = LogicalParent; parent != null; parent = parent.LogicalParent)
		{
			if (parent is MenuItem item) item.IsSubmenuOpen = false;
			else if (parent is ContextMenu menu)
			{
				menu.IsOpen = false;
				return;
			}
		}
	}
}
