using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>The visual states of the items of a selector: pointer over, pressed, selected and disabled, in one group.</summary>
public partial class SelectorItem
{
	/// <summary>Set by the owner for the item the keyboard is on: it shows as pointer over.</summary>
	internal bool Highlighted
	{
		get => _highlighted;
		set
		{
			if (_highlighted == value)
				return;
			_highlighted = value;
			if (IsTemplated)
				UpdateVisualState(false);
		}
	}

	bool _highlighted;

	/// <summary>The common state: Normal, PointerOver, Pressed or Disabled, prefixed with Selected when selected.</summary>
	internal string CommonStateName()
	{
		string name = !IsEnabled ? "Disabled" : PressedCore && PointerOverCore ? "Pressed"
			: PointerOverCore || _highlighted ? "PointerOver" : "Normal";
		if (!IsSelected)
			return name;
		return name == "Normal" ? "Selected" : "Selected" + name;
	}

	/// <summary>Raised whenever the item recomputes its visual state, for the presenters of its template.</summary>
	internal event global::System.Action? StateChanged;

	internal override void UpdateVisualState(bool useTransitions)
	{
		StateChanged?.Invoke();
		if (VisualStateRoot == null)
			return;
		VisualStateManager.GoToState(this, CommonStateName(), useTransitions);
		UpdateExtraStates(useTransitions);
	}

	/// <summary>Set by the owner for the item the keyboard is on: it draws the focus visual.</summary>
	internal bool KeyFocused
	{
		get => _keyFocused;
		set
		{
			if (_keyFocused == value)
				return;
			_keyFocused = value;
			if (IsTemplated)
				UpdateVisualState(false);
		}
	}

	bool _keyFocused;

	// The groups of the list item templates; a template without them (ComboBoxItem) ignores the calls.
	internal override void UpdateExtraStates(bool useTransitions)
	{
		var owner = ItemsControl.ItemsControlFromItemContainer(this) as ListViewBase;
		var mode = owner?.SelectionMode ?? ListViewSelectionMode.None;
		bool multi = mode == ListViewSelectionMode.Multiple && (owner?.IsMultiSelectCheckBoxEnabled ?? true);
		VisualStateManager.GoToState(this, multi ? "MultiSelectEnabled" : "MultiSelectDisabled", useTransitions);
		VisualStateManager.GoToState(
			this, IsSelected && !multi && mode != ListViewSelectionMode.None
				? "SelectionIndicatorVisible" : "SelectionIndicatorHidden", useTransitions);
		VisualStateManager.GoToState(this, IsSelected ? "CheckChecked" : "CheckUnchecked", useTransitions);
		VisualStateManager.GoToState(this, _keyFocused ? "Focused" : "Unfocused", useTransitions);
	}
}
