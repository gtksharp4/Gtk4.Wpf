using System;
using System.Linq;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Keyboard selection of ListView and GridView. The item the keyboard is on (the focus index, drawn with the focus
/// visual) moves with the arrows, Home and End; what that does to the selection depends on the mode: Single and
/// Extended select it (Extended extends from the anchor with Shift and only moves with Ctrl), Multiple only moves.
/// Space selects or toggles, Ctrl+A selects all in the multiple modes.
/// </summary>
public partial class ListViewBase
{
	int _focusIndex = -1;

	/// <summary>Columns of a grid, for the Up and Down arrows; null measures them from the containers.</summary>
	internal int? ColumnsOverride { get; set; }

	/// <summary>The index the keyboard is on, or -1.</summary>
	internal int FocusIndex => _focusIndex;

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled)
			return;
		var modifiers = WpfInput.Keyboard.Modifiers;
		e.Handled = HandleKey(
			e.Key, (modifiers & WpfInput.ModifierKeys.Control) != 0, (modifiers & WpfInput.ModifierKeys.Shift) != 0);
	}

	internal void RefreshItemStates()
	{
		foreach (var container in Containers)
			if (container is SelectorItem item)
				item.RefreshVisualState(false);
	}

	internal int Columns()
	{
		if (ColumnsOverride is { } fixedColumns)
			return Math.Max(1, fixedColumns);
		if (this is not GridView || Containers.Count == 0 || Containers[0] is not FrameworkElement first)
			return 1;
		double cell = first.ActualWidth + first.Margin.Left + first.Margin.Right;
		return cell <= 0 ? 1 : Math.Max(1, (int)(Presenter.ActualWidth / cell));
	}

	/// <summary>Moves the keyboard focus index and applies the selection rule of the mode; false when the key is unused.</summary>
	internal bool HandleKey(VirtualKey key, bool ctrl, bool shift)
	{
		int count = Items.Count;
		if (count == 0)
			return false;
		int current = _focusIndex >= 0 ? _focusIndex : _anchor >= 0 ? _anchor : SelectedIndexes.Count > 0 ? SelectedIndexes[0] : -1;
		int columns = Columns();
		bool grid = this is GridView;
		int target;
		switch (key)
		{
			case VirtualKey.Down: target = current < 0 ? 0 : current + (grid ? columns : 1); break;
			case VirtualKey.Up: target = current < 0 ? 0 : current - (grid ? columns : 1); break;
			case VirtualKey.Right when grid: target = current < 0 ? 0 : current + 1; break;
			case VirtualKey.Left when grid: target = current < 0 ? 0 : current - 1; break;
			case VirtualKey.Home: target = 0; break;
			case VirtualKey.End: target = count - 1; break;
			case VirtualKey.PageDown: target = current + 10; break;
			case VirtualKey.PageUp: target = current - 10; break;
			case VirtualKey.A when ctrl && AllowsMultipleSelection:
				SelectAll();
				return true;
			case VirtualKey.Space:
				return Activate(current, ctrl);
			default:
				return false;
		}
		target = Math.Max(0, Math.Min(count - 1, target));
		MoveTo(target, current, ctrl, shift);
		return true;
	}

	void MoveTo(int target, int current, bool ctrl, bool shift)
	{
		SetKeyFocus(target);
		switch (SelectionMode)
		{
			case ListViewSelectionMode.Single:
				if (SelectionFollowsFocus)
				{
					SetSelection(new[] { target });
					_anchor = target;
				}
				break;
			case ListViewSelectionMode.Extended:
				if (shift)
				{
					if (_anchor < 0)
						_anchor = current >= 0 ? current : target;
					SetSelection(Enumerable.Range(Math.Min(_anchor, target), Math.Abs(target - _anchor) + 1));
				}
				else if (!ctrl)
				{
					SetSelection(new[] { target });
					_anchor = target;
				}
				break;
		}
	}

	bool Activate(int current, bool ctrl)
	{
		if (current < 0 || !SelectionEnabled)
			return false;
		var selected = SelectedIndexes;
		switch (SelectionMode)
		{
			case ListViewSelectionMode.Multiple:
				SetSelection(selected.Contains(current) ? selected.Where(i => i != current) : selected.Concat(new[] { current }));
				_anchor = current;
				break;
			case ListViewSelectionMode.Extended when ctrl:
				SetSelection(selected.Contains(current) ? selected.Where(i => i != current) : selected.Concat(new[] { current }));
				_anchor = current;
				break;
			default:
				SetSelection(new[] { current });
				_anchor = current;
				break;
		}
		SetKeyFocus(current);
		return true;
	}

	void SetKeyFocus(int index)
	{
		if (_focusIndex >= 0 && ContainerFromIndex(_focusIndex) is SelectorItem old)
			old.KeyFocused = false;
		_focusIndex = index;
		if (ContainerFromIndex(index) is SelectorItem now)
			now.KeyFocused = true;
		if (index >= 0 && index < Items.Count)
			ScrollIntoView(Items[index]);
	}
}
