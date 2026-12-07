using System;
using Microsoft.UI.Input;
using global::Windows.Devices.Input;

namespace Microsoft.UI.Input.Interop;

/// <summary>
/// Finds the pen behind a <see cref="PointerPoint"/>. A point of the layer is always from the mouse
/// (<see cref="PointerPoint.PointerDeviceType"/>), so the answer is null, as the real call gives for a point that is not
/// from a pen.
/// </summary>
public static class PenDeviceInterop
{
	public static PenDevice FromPointerPoint(PointerPoint pointerPoint)
	{
		if (pointerPoint == null)
			throw new ArgumentNullException(nameof(pointerPoint));
		return pointerPoint.PointerDeviceType == PointerDeviceType.Pen ? PenDevice.GetFromPointerId(pointerPoint.PointerId) : null!;
	}
}
