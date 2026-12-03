namespace Microsoft.UI.Xaml.Controls;

public partial class Control
{
	/// <summary>Whether the pointer is over the control, as the visual state tracking sees it.</summary>
	internal bool PointerOverCore => _pointerOver;

	/// <summary>Whether the pointer is held down on the control.</summary>
	internal bool PressedCore => _pressed;

	/// <summary>Re-evaluates the visual states, for a control whose state depends on more than the tracked input.</summary>
	internal void RefreshVisualState(bool useTransitions) => UpdateVisualState(useTransitions);
}
