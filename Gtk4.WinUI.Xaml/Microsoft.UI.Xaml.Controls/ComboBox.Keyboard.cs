using System;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Microsoft.UI.Xaml.Controls;

public partial class ComboBox
{
	protected override void OnTapped(TappedRoutedEventArgs e)
	{
		base.OnTapped(e);
		if (e.Handled || IsEditable || !IsEnabled)
			return;
		IsDropDownOpen = !IsDropDownOpen;
		e.Handled = true;
	}

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled)
			return;
		bool alt = (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Alt) != 0;
		e.Handled = HandleKey(e.Key, alt);
	}

	protected override void OnCharacterReceived(CharacterReceivedRoutedEventArgs e)
	{
		base.OnCharacterReceived(e);
		if (!e.Handled && !char.IsControl(e.Character))
			e.Handled = HandleCharacter(e.Character);
	}

	void OnEditorKeyDown(object sender, KeyRoutedEventArgs e)
	{
		if (e.Key == VirtualKey.Enter)
		{
			var args = new ComboBoxTextSubmittedEventArgs(Text);
			_textSubmitted?.Invoke(this, args);
			if (!args.Handled)
				SelectMatchingText(Text);
			IsDropDownOpen = false;
			e.Handled = true;
		}
	}

	/// <summary>
	/// The key behaviour: closed, Up/Down/Home/End select; Space, Enter, F4 and Alt+Up/Down open. Open, the arrows and
	/// Home/End move the highlight (and select when <see cref="SelectionChangedTrigger"/> is Always), Enter and Space
	/// commit it, Escape closes. Returns whether the key was used.
	/// </summary>
	internal bool HandleKey(VirtualKey key, bool alt)
	{
		if (!IsEnabled)
			return false;
		if (key == VirtualKey.F4 || (alt && (key == VirtualKey.Up || key == VirtualKey.Down)))
		{
			IsDropDownOpen = !IsDropDownOpen;
			return true;
		}
		if (key == VirtualKey.Escape)
		{
			if (!IsDropDownOpen)
				return false;
			IsDropDownOpen = false;
			return true;
		}
		if (IsEditable && (key == VirtualKey.Space || key == VirtualKey.Home || key == VirtualKey.End))
			return false;
		int count = Items.Count;
		switch (key)
		{
			case VirtualKey.Enter:
			case VirtualKey.Space:
				if (!IsDropDownOpen)
				{
					if (IsEditable)
						return false;
					IsDropDownOpen = true;
				}
				else
					Commit(HighlightIndex >= 0 ? HighlightIndex : SelectedIndex);
				return true;
			case VirtualKey.Down: return Move(1, count);
			case VirtualKey.Up: return Move(-1, count);
			case VirtualKey.Home: return MoveTo(0);
			case VirtualKey.End: return MoveTo(count - 1);
			case VirtualKey.PageDown: return Move(5, count);
			case VirtualKey.PageUp: return Move(-5, count);
			default: return false;
		}
	}

	bool Move(int delta, int count)
	{
		if (count == 0)
			return true;
		int from = IsDropDownOpen ? HighlightIndex : SelectedIndex;
		return MoveTo(Math.Max(0, Math.Min(count - 1, from < 0 ? (delta > 0 ? 0 : count - 1) : from + delta)));
	}

	bool MoveTo(int index)
	{
		if (index < 0 || index >= Items.Count)
			return true;
		if (!IsDropDownOpen || SelectionChangedTrigger == ComboBoxSelectionChangedTrigger.Always)
			SelectedIndex = index;
		if (IsDropDownOpen)
			SetHighlight(index);
		return true;
	}


	/// <summary>Type-ahead: the typed prefix (kept for a second) selects the next item that starts with it.</summary>
	internal bool HandleCharacter(char c) => !IsEditable && IsTextSearchEnabled && SearchFor(c);

	// The search itself: the typed prefix (kept for a second) selects the next item that starts with it.
	bool SearchFor(char c)
	{
		var now = DateTime.UtcNow;
		_search = (now - _searchTime).TotalMilliseconds > 1000 ? c.ToString() : _search + c;
		_searchTime = now;
		int count = Items.Count;
		int start = (_search.Length == 1 ? (IsDropDownOpen ? HighlightIndex : SelectedIndex) + 1 : Math.Max(SelectedIndex, 0));
		for (int step = 0; step < count; step++)
		{
			int i = (start + step) % count;
			if (TextOf(Items[i]).StartsWith(_search, StringComparison.CurrentCultureIgnoreCase))
				return MoveTo(i);
		}
		return false;
	}
}
