using System;
using Microsoft.UI.Input;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Input;

/// <summary>The pointer of an input event. The layer has one: the mouse.</summary>
public sealed class Pointer
{
	internal static Pointer Mouse { get; } = new Pointer();

	Pointer()
	{
	}

	public bool IsInContact =>
		WpfInput.Mouse.LeftButton == WpfInput.MouseButtonState.Pressed
		|| WpfInput.Mouse.RightButton == WpfInput.MouseButtonState.Pressed
		|| WpfInput.Mouse.MiddleButton == WpfInput.MouseButtonState.Pressed;

	public bool IsInRange => true;

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public uint PointerId => 1;
}
