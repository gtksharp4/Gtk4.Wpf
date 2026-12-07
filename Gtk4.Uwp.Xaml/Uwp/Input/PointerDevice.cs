using System.Collections.Generic;
using Windows.Foundation;

namespace Windows.Devices.Input
{
	public struct PointerDeviceUsage
	{
		public uint UsagePage;
		public uint Usage;
		public int MinLogical;
		public int MaxLogical;
		public int MinPhysical;
		public int MaxPhysical;
		public uint Unit;
		public float PhysicalMultiplier;

		public PointerDeviceUsage(uint _UsagePage, uint _Usage, int _MinLogical, int _MaxLogical, int _MinPhysical,
			int _MaxPhysical, uint _Unit, float _PhysicalMultiplier)
		{
			UsagePage = _UsagePage;
			Usage = _Usage;
			MinLogical = _MinLogical;
			MaxLogical = _MaxLogical;
			MinPhysical = _MinPhysical;
			MaxPhysical = _MaxPhysical;
			Unit = _Unit;
			PhysicalMultiplier = _PhysicalMultiplier;
		}
	}

	/// <summary>
	/// The pointing device behind a pointer. GTK input reaches the layer as mouse events, so there is one device, a
	/// mouse: it is not integrated, has no contact limit, no digitizer rectangle and no usages.
	/// </summary>
	public sealed class PointerDevice
	{
		static readonly PointerDevice _mouse = new PointerDevice();

		PointerDevice()
		{
		}

		public bool IsIntegrated => false;

		public uint MaxContacts => 0;

		public uint MaxPointersWithZDistance => 0;

		public Rect PhysicalDeviceRect => new Rect(0, 0, 0, 0);

		public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

		public Rect ScreenRect => new Rect(0, 0, 0, 0);

		public IReadOnlyList<PointerDeviceUsage> SupportedUsages => new PointerDeviceUsage[0];

		public static PointerDevice GetPointerDevice(uint pointerId) => _mouse;

		public static IReadOnlyList<PointerDevice> GetPointerDevices() => new[] { _mouse };
	}
}
