using System;

namespace Windows.Devices.Input;

/// <summary>
/// A pen. The layer's pointer input is the mouse (see <c>PointerPoint</c>): no pen is ever reported, so
/// <see cref="GetFromPointerId"/> finds none. <c>SimpleHapticsController</c> of the real type is not provided.
/// </summary>
public sealed class PenDevice
{
	internal PenDevice(Guid id)
	{
		PenId = id;
	}

	public Guid PenId { get; }

	/// <summary>The pen that produced the pointer, or null: the pointer is not from a pen (the mouse, or no pointer).</summary>
	public static PenDevice GetFromPointerId(uint pointerId) => null!;
}
