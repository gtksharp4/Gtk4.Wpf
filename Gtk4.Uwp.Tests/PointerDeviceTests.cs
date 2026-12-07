using System;
using System.Linq;
using Gtk4.WinUI.Tests;
using Windows.Devices.Input;
using Windows.UI.Input;
using Xunit;

namespace Gtk4.Uwp.Tests;

/// <summary>PointerPoint.PointerDevice: the one mouse GTK input gives.</summary>
public class PointerDeviceTests : GtkTestBase
{
	[Fact]
	public void A_pointer_point_reports_the_mouse_device()
	{
		Run(() =>
		{
			var device = PointerPoint.GetCurrentPoint(1).PointerDevice;

			Assert.Equal(PointerDeviceType.Mouse, device.PointerDeviceType);
			Assert.False(device.IsIntegrated);
			Assert.Equal(1u, device.MaxContacts);
			Assert.Empty(device.SupportedUsages);
			Assert.Same(device, PointerDevice.GetPointerDevice(1));
			Assert.Same(device, Assert.Single(PointerDevice.GetPointerDevices()));
		});
	}

	[Fact]
	public void A_usage_keeps_its_fields()
	{
		var usage = new PointerDeviceUsage(1, 2, 3, 4, 5, 6, 7, 0.5f);

		Assert.Equal((1u, 2u, 3, 4, 5, 6, 7u, 0.5f), (usage.UsagePage, usage.Usage, usage.MinLogical, usage.MaxLogical,
			usage.MinPhysical, usage.MaxPhysical, usage.Unit, usage.PhysicalMultiplier));
	}
}
