using System;
using System.Runtime.InteropServices;

namespace Microsoft.Windows.System.Power;

/// <summary>Windows: <c>GetSystemPowerStatus</c> and the effective power overlay of <c>powrprof</c>.</summary>
sealed class WindowsPowerSource : IPowerSource, IPowerNotifier
{
	static readonly Guid BatterySaverOverlay = new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a");
	static readonly Guid BetterBatteryOverlay = new Guid("3af9b8d9-7c97-431d-ad78-34a8bfea439f");
	static readonly Guid HighPerformanceOverlay = new Guid("ded574b5-45a0-4f42-8737-46345c09c238");
	static readonly Guid MaxPerformanceOverlay = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");

	public event Action<bool>? Notified
	{
		add => WindowsPowerNotifications.Notified += value;
		remove => WindowsPowerNotifications.Notified -= value;
	}

	public PowerSnapshot Read()
	{
		var snapshot = ReadStatus();
		WindowsPowerNotifications.Merge(snapshot);
		return snapshot;
	}

	static PowerSnapshot ReadStatus()
	{
		if (!GetSystemPowerStatus(out var status))
			return new PowerSnapshot();
		var overlay = Guid.Empty;
		try
		{
			if (PowerGetEffectiveOverlayScheme(out var scheme) == 0)
				overlay = scheme;
		}
		catch (EntryPointNotFoundException)
		{
			// Before Windows 10 1709 there is no overlay scheme: the mode stays Balanced.
		}
		catch (DllNotFoundException)
		{
		}
		return Map(status.ACLineStatus, status.BatteryFlag, status.BatteryLifePercent, status.SystemStatusFlag,
			status.BatteryLifeTime, overlay);
	}

	internal static PowerSnapshot Map(byte acLine, byte batteryFlag, byte percent, byte systemFlag, uint lifeSeconds,
		Guid overlay)
	{
		bool noBattery = batteryFlag == 255 || (batteryFlag & 128) != 0;
		bool charging = !noBattery && (batteryFlag & 8) != 0;
		bool onAc = acLine == 1 || (acLine == 255 && noBattery);
		var snapshot = new PowerSnapshot
		{
			PowerSourceKind = onAc ? PowerSourceKind.AC : PowerSourceKind.DC,
			PowerSupplyStatus = onAc ? PowerSupplyStatus.Adequate : PowerSupplyStatus.NotPresent,
			BatteryStatus = noBattery ? BatteryStatus.NotPresent
				: charging ? BatteryStatus.Charging
				: onAc ? BatteryStatus.Idle : BatteryStatus.Discharging,
			RemainingChargePercent = noBattery || percent > 100 ? 100 : percent,
			EnergySaverStatus = (systemFlag & 1) != 0 ? EnergySaverStatus.On : EnergySaverStatus.Off,
			EffectivePowerMode = Mode(overlay),
		};
		if (!noBattery && !onAc && lifeSeconds != uint.MaxValue)
			snapshot.RemainingDischargeTime = TimeSpan.FromSeconds(lifeSeconds);
		return snapshot;
	}

	static EffectivePowerMode Mode(Guid overlay)
	{
		if (overlay == BatterySaverOverlay)
			return EffectivePowerMode.BatterySaver;
		if (overlay == BetterBatteryOverlay)
			return EffectivePowerMode.BetterBattery;
		if (overlay == HighPerformanceOverlay)
			return EffectivePowerMode.HighPerformance;
		if (overlay == MaxPerformanceOverlay)
			return EffectivePowerMode.MaxPerformance;
		return EffectivePowerMode.Balanced;
	}

	[StructLayout(LayoutKind.Sequential)]
	struct SystemPowerStatus
	{
		public byte ACLineStatus;
		public byte BatteryFlag;
		public byte BatteryLifePercent;
		public byte SystemStatusFlag;
		public uint BatteryLifeTime;
		public uint BatteryFullLifeTime;
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	static extern bool GetSystemPowerStatus(out SystemPowerStatus status);

	[DllImport("powrprof.dll")]
	static extern uint PowerGetEffectiveOverlayScheme(out Guid effectiveOverlayGuid);
}
