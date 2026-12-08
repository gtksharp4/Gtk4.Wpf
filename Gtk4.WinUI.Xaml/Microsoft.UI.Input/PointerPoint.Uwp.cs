namespace Microsoft.UI.Input;

public sealed partial class PointerPoint
{
	/// <summary>The device behind the pointer: always the mouse (see <c>PointerDevice</c>).</summary>
	public global::Windows.Devices.Input.PointerDevice PointerDevice =>
		global::Windows.Devices.Input.PointerDevice.GetPointerDevice(PointerId);
}
