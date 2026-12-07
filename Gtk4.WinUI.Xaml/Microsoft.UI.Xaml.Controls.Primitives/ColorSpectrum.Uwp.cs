namespace Microsoft.UI.Xaml.Controls.Primitives;

public partial class ColorSpectrum
{
	// UWP has no InputKeyboardSource: the engine's keyboard modifiers say whether Shift is down.
	static bool IsShiftDown() =>
		(global::System.Windows.Input.Keyboard.Modifiers & global::System.Windows.Input.ModifierKeys.Shift) != 0;
}
