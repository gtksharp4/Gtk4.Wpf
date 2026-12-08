using System;
using System.Runtime.InteropServices;

namespace Microsoft.Windows.System.Power;

/// <summary>macOS: the IOKit power-source API (<c>IOPS*</c>), read through CoreFoundation.</summary>
sealed class MacPowerSource : IPowerSource
{
	const string IOKit = "/System/Library/Frameworks/IOKit.framework/IOKit";
	const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
	const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
	const uint Utf8 = 0x08000100;
	const int SInt32Type = 3;

	public PowerSnapshot Read()
	{
		var snapshot = new PowerSnapshot { DisplayStatus = Display() };
		IntPtr info = IntPtr.Zero;
		IntPtr list = IntPtr.Zero;
		try
		{
			info = IOPSCopyPowerSourcesInfo();
			if (info == IntPtr.Zero)
				return snapshot;
			bool onAc = Text(IOPSGetProvidingPowerSourceType(info)) != "Battery Power";
			snapshot.PowerSourceKind = onAc ? PowerSourceKind.AC : PowerSourceKind.DC;
			snapshot.PowerSupplyStatus = onAc ? PowerSupplyStatus.Adequate : PowerSupplyStatus.NotPresent;
			list = IOPSCopyPowerSourcesList(info);
			long count = list == IntPtr.Zero ? 0 : CFArrayGetCount(list);
			for (long i = 0; i < count; i++)
			{
				var description = IOPSGetPowerSourceDescription(info, CFArrayGetValueAtIndex(list, i));
				if (description == IntPtr.Zero || Value(description, "Type") != "InternalBattery")
					continue;
				int? current = Int(description, "Current Capacity");
				int? max = Int(description, "Max Capacity");
				if (current != null && max is > 0)
					snapshot.RemainingChargePercent = Math.Max(0, Math.Min(100, current.Value * 100 / max.Value));
				bool charging = Boolean(description, "Is Charging");
				snapshot.BatteryStatus = charging ? BatteryStatus.Charging
					: onAc ? BatteryStatus.Idle : BatteryStatus.Discharging;
				if (snapshot.BatteryStatus == BatteryStatus.Discharging && Int(description, "Time to Empty") is > 0 and var minutes)
					snapshot.RemainingDischargeTime = TimeSpan.FromMinutes(minutes);
				break;
			}
		}
		catch (DllNotFoundException)
		{
		}
		catch (EntryPointNotFoundException)
		{
		}
		finally
		{
			if (list != IntPtr.Zero)
				CFRelease(list);
			if (info != IntPtr.Zero)
				CFRelease(info);
		}
		return snapshot;
	}

	// The main display asleep (CoreGraphics); any failure to ask counts as on.
	static DisplayStatus Display()
	{
		try
		{
			return CGDisplayIsAsleep(CGMainDisplayID()) != 0 ? DisplayStatus.Off : DisplayStatus.On;
		}
		catch (DllNotFoundException)
		{
			return DisplayStatus.On;
		}
		catch (EntryPointNotFoundException)
		{
			return DisplayStatus.On;
		}
	}

	static string? Value(IntPtr dictionary, string key) => Text(Get(dictionary, key));

	static int? Int(IntPtr dictionary, string key)
	{
		var number = Get(dictionary, key);
		return number != IntPtr.Zero && CFNumberGetValue(number, SInt32Type, out int value) ? value : null;
	}

	static bool Boolean(IntPtr dictionary, string key)
	{
		var value = Get(dictionary, key);
		return value != IntPtr.Zero && CFBooleanGetValue(value);
	}

	static IntPtr Get(IntPtr dictionary, string key)
	{
		var name = CFStringCreateWithCString(IntPtr.Zero, key, Utf8);
		try
		{
			return CFDictionaryGetValue(dictionary, name);
		}
		finally
		{
			CFRelease(name);
		}
	}

	static string? Text(IntPtr cfString)
	{
		if (cfString == IntPtr.Zero)
			return null;
		var buffer = new byte[256];
		return CFStringGetCString(cfString, buffer, buffer.Length, Utf8)
			? global::System.Text.Encoding.UTF8.GetString(buffer, 0, Array.IndexOf(buffer, (byte)0))
			: null;
	}

	[DllImport(CoreGraphics)]
	static extern uint CGMainDisplayID();

	[DllImport(CoreGraphics)]
	static extern int CGDisplayIsAsleep(uint display);

	[DllImport(IOKit)]
	static extern IntPtr IOPSCopyPowerSourcesInfo();

	[DllImport(IOKit)]
	static extern IntPtr IOPSCopyPowerSourcesList(IntPtr blob);

	[DllImport(IOKit)]
	static extern IntPtr IOPSGetPowerSourceDescription(IntPtr blob, IntPtr source);

	[DllImport(IOKit)]
	static extern IntPtr IOPSGetProvidingPowerSourceType(IntPtr blob);

	[DllImport(CoreFoundation)]
	static extern long CFArrayGetCount(IntPtr array);

	[DllImport(CoreFoundation)]
	static extern IntPtr CFArrayGetValueAtIndex(IntPtr array, long index);

	[DllImport(CoreFoundation)]
	static extern IntPtr CFDictionaryGetValue(IntPtr dictionary, IntPtr key);

	[DllImport(CoreFoundation, CharSet = CharSet.Ansi)]
	static extern IntPtr CFStringCreateWithCString(IntPtr allocator, string text, uint encoding);

	[DllImport(CoreFoundation)]
	[return: MarshalAs(UnmanagedType.I1)]
	static extern bool CFStringGetCString(IntPtr text, byte[] buffer, long size, uint encoding);

	[DllImport(CoreFoundation)]
	[return: MarshalAs(UnmanagedType.I1)]
	static extern bool CFNumberGetValue(IntPtr number, int type, out int value);

	[DllImport(CoreFoundation)]
	[return: MarshalAs(UnmanagedType.I1)]
	static extern bool CFBooleanGetValue(IntPtr value);

	[DllImport(CoreFoundation)]
	static extern void CFRelease(IntPtr value);
}
