using System;

namespace Microsoft.Windows.System.Power;

/// <summary>One reading of the power state of the machine.</summary>
sealed class PowerSnapshot
{
	public BatteryStatus BatteryStatus { get; set; } = BatteryStatus.NotPresent;

	public PowerSupplyStatus PowerSupplyStatus { get; set; } = PowerSupplyStatus.Adequate;

	public PowerSourceKind PowerSourceKind { get; set; } = PowerSourceKind.AC;

	public int RemainingChargePercent { get; set; } = 100;

	public TimeSpan RemainingDischargeTime { get; set; } = TimeSpan.MaxValue;

	public EnergySaverStatus EnergySaverStatus { get; set; } = EnergySaverStatus.Disabled;

	public EffectivePowerMode EffectivePowerMode { get; set; } = EffectivePowerMode.Balanced;

	public DisplayStatus DisplayStatus { get; set; } = DisplayStatus.On;

	public UserPresenceStatus UserPresenceStatus { get; set; } = UserPresenceStatus.Present;

	public SystemSuspendStatus SystemSuspendStatus { get; set; } = SystemSuspendStatus.Uninitialized;
}

/// <summary>
/// A source that is told by the system when something changed (Windows power notifications): the argument is true
/// when the notification is the system-idle one.
/// </summary>
interface IPowerNotifier
{
	event Action<bool> Notified;
}

/// <summary>Reads the power state from the operating system.</summary>
interface IPowerSource
{
	PowerSnapshot Read();
}
