namespace Microsoft.UI.Xaml.Controls.Primitives;

public partial class ColorSpectrum
{
	static bool IsShiftDown() =>
		(global::Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(
			global::Windows.System.VirtualKey.Shift) & global::Windows.UI.Core.CoreVirtualKeyStates.Down) != 0;
}
