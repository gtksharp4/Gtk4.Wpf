using System.Collections.Generic;
using System.Linq;
using global::Windows.System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Keyboard use of an open menu: Up and Down move the current row (wrapping, skipping separators and disabled rows),
/// Home and End jump to the ends, Enter and Space press the row, Right opens a submenu and enters it, Left closes the
/// submenu that holds the current row. Keys go to the deepest open submenu.
/// </summary>
public partial class MenuFlyout
{
	readonly Dictionary<object, int> _keyRow = new Dictionary<object, int>();

	/// <summary>The row the keyboard is on in the deepest open menu level, or null.</summary>
	internal MenuFlyoutItemBase? KeyItem
	{
		get
		{
			var (items, owner) = DeepestLevel();
			var rows = Rows(items);
			return _keyRow.TryGetValue(owner ?? (object)this, out int at) && at >= 0 && at < rows.Count ? rows[at] : null;
		}
	}

	internal override bool HandleMenuKey(global::Windows.System.VirtualKey key)
	{
		var (items, owner) = DeepestLevel();
		var rows = Rows(items);
		if (rows.Count == 0)
			return false;
		object level = owner ?? (object)this;
		int current = _keyRow.TryGetValue(level, out int at) && at < rows.Count ? at : -1;
		switch (key)
		{
			case VirtualKey.Down:
				_keyRow[level] = (current + 1) % rows.Count;
				return Focused(rows[_keyRow[level]]);
			case VirtualKey.Up:
				_keyRow[level] = current <= 0 ? rows.Count - 1 : current - 1;
				return Focused(rows[_keyRow[level]]);
			case VirtualKey.Home:
				_keyRow[level] = 0;
				return Focused(rows[0]);
			case VirtualKey.End:
				_keyRow[level] = rows.Count - 1;
				return Focused(rows[rows.Count - 1]);
			case VirtualKey.Enter:
			case VirtualKey.Space:
				return current >= 0 && Press(rows[current]);
			case VirtualKey.Right:
				if (current >= 0 && rows[current] is MenuFlyoutSubItem sub && !sub.IsSubmenuOpen)
				{
					sub.ToggleSubmenu();
					_keyRow[sub] = 0;
					var inner = Rows(sub.Items);
					if (inner.Count > 0)
						Focused(inner[0]);
					return true;
				}
				return false;
			case VirtualKey.Left:
				if (owner != null)
				{
					owner.CloseSubmenu();
					owner.Peer.Focus();
					return true;
				}
				return false;
			default:
				return false;
		}
	}

	internal override void OnKeyboardReset() => _keyRow.Clear();

	internal override bool OwnsTopOverlay(Window window) =>
		DeepestLevel().Owner?.Submenu?.Card is { } card && window.IsTopOverlay(card);

	(IList<MenuFlyoutItemBase> Items, MenuFlyoutSubItem? Owner) DeepestLevel()
	{
		IList<MenuFlyoutItemBase> items = _items;
		MenuFlyoutSubItem? owner = null;
		while (true)
		{
			var open = items.OfType<MenuFlyoutSubItem>().FirstOrDefault(s => s.IsSubmenuOpen);
			if (open == null)
				return (items, owner);
			owner = open;
			items = open.Items;
		}
	}

	static List<MenuFlyoutItemBase> Rows(IList<MenuFlyoutItemBase> items) =>
		items.Where(i => i is not MenuFlyoutSeparator && i.IsEnabled).ToList();

	static bool Focused(MenuFlyoutItemBase row)
	{
		row.Peer.Focus();
		return true;
	}

	static bool Press(MenuFlyoutItemBase row)
	{
		switch (row)
		{
			case MenuFlyoutSubItem sub:
				sub.ToggleSubmenu();
				return true;
			case MenuFlyoutItem item:
				item.Activate();
				return true;
			default:
				return false;
		}
	}
}
