using System;
using System.Runtime.InteropServices;
using System.Threading;
using global::Windows.Foundation;
using Mode = Microsoft.Windows.System.Power.EffectivePowerMode;

namespace Microsoft.Windows.System.Power;

/// <summary>
/// The power state of the machine, read from the operating system: Windows (<c>GetSystemPowerStatus</c> and the
/// effective power overlay), Linux (<c>/sys/class/power_supply</c> and the ACPI platform profile) and macOS (IOKit
/// power sources). A value the system cannot give has its "not present" or default value: no battery gives
/// <see cref="BatteryStatus.NotPresent"/>, a remaining charge of 100 and a remaining discharge time of
/// <see cref="TimeSpan.MaxValue"/>; the power mode is <see cref="Mode.Balanced"/> where the system has no mode.
/// The changed events are raised from a poll of the system every two seconds while a handler is attached, on a
/// thread-pool thread, when the value differs from the last poll.
/// On Windows <see cref="DisplayStatus"/>, <see cref="UserPresenceStatus"/>, <see cref="SystemSuspendStatus"/> and
/// <see cref="SystemIdleStatusChanged"/> come from the system's power notifications (session display state, session
/// user presence, suspend and resume, and the idle background task setting), and their events are raised from the
/// notification itself. On Linux the display state is the DPMS state of the connected connectors and
/// <see cref="UserPresenceStatus"/> is Absent while systemd-logind reports the session as not active; on macOS the display
/// state is whether the main display sleeps (all polled). Where the system has no source a value keeps its default
/// (<see cref="DisplayStatus.On"/>, <see cref="UserPresenceStatus.Present"/>,
/// <see cref="SystemSuspendStatus.Uninitialized"/>), <see cref="DisplayStatus.Dimmed"/> is Windows only, and outside
/// Windows <see cref="SystemSuspendStatus"/> is never set and <see cref="SystemIdleStatusChanged"/> never raised.
/// <see cref="EnergySaverStatus"/> is <see cref="EnergySaverStatus.Disabled"/> where the system has no
/// energy saver (macOS, a Linux without a platform profile).
/// </summary>
public static class PowerManager
{
	static readonly object _gate = new object();
	static IPowerSource? _source;
	static PowerSnapshot? _last;
	static Timer? _timer;
	static int _subscribers;

	static EventHandler<object>? _batteryStatusChanged;
	static EventHandler<object>? _displayStatusChanged;
	static EventHandler<object>? _effectivePowerModeChanged;
	static EventHandler<object>? _energySaverStatusChanged;
	static EventHandler<object>? _powerSourceKindChanged;
	static EventHandler<object>? _powerSupplyStatusChanged;
	static EventHandler<object>? _remainingChargePercentChanged;
	static EventHandler<object>? _remainingDischargeTimeChanged;
	static EventHandler<object>? _systemIdleStatusChanged;
	static EventHandler<object>? _systemSuspendStatusChanged;
	static EventHandler<object>? _userPresenceStatusChanged;

	public static BatteryStatus BatteryStatus => Read().BatteryStatus;

	public static DisplayStatus DisplayStatus => Read().DisplayStatus;

	public static IAsyncOperation<Mode> EffectivePowerMode =>
		global::Windows.Foundation.Async.Run(() => Read().EffectivePowerMode);

	public static Mode EffectivePowerMode2 => Read().EffectivePowerMode;

	public static EnergySaverStatus EnergySaverStatus => Read().EnergySaverStatus;

	public static PowerSourceKind PowerSourceKind => Read().PowerSourceKind;

	public static PowerSupplyStatus PowerSupplyStatus => Read().PowerSupplyStatus;

	public static int RemainingChargePercent => Read().RemainingChargePercent;

	public static TimeSpan RemainingDischargeTime => Read().RemainingDischargeTime;

	public static SystemSuspendStatus SystemSuspendStatus => Read().SystemSuspendStatus;

	public static UserPresenceStatus UserPresenceStatus => Read().UserPresenceStatus;

	public static event EventHandler<object> BatteryStatusChanged
	{
		add => Attach(ref _batteryStatusChanged, value);
		remove => Detach(ref _batteryStatusChanged, value);
	}

	public static event EventHandler<object> DisplayStatusChanged
	{
		add => Attach(ref _displayStatusChanged, value);
		remove => Detach(ref _displayStatusChanged, value);
	}

	public static event EventHandler<object> EffectivePowerModeChanged
	{
		add => Attach(ref _effectivePowerModeChanged, value);
		remove => Detach(ref _effectivePowerModeChanged, value);
	}

	public static event EventHandler<object> EnergySaverStatusChanged
	{
		add => Attach(ref _energySaverStatusChanged, value);
		remove => Detach(ref _energySaverStatusChanged, value);
	}

	public static event EventHandler<object> PowerSourceKindChanged
	{
		add => Attach(ref _powerSourceKindChanged, value);
		remove => Detach(ref _powerSourceKindChanged, value);
	}

	public static event EventHandler<object> PowerSupplyStatusChanged
	{
		add => Attach(ref _powerSupplyStatusChanged, value);
		remove => Detach(ref _powerSupplyStatusChanged, value);
	}

	public static event EventHandler<object> RemainingChargePercentChanged
	{
		add => Attach(ref _remainingChargePercentChanged, value);
		remove => Detach(ref _remainingChargePercentChanged, value);
	}

	public static event EventHandler<object> RemainingDischargeTimeChanged
	{
		add => Attach(ref _remainingDischargeTimeChanged, value);
		remove => Detach(ref _remainingDischargeTimeChanged, value);
	}

	public static event EventHandler<object> SystemIdleStatusChanged
	{
		add => Attach(ref _systemIdleStatusChanged, value);
		remove => Detach(ref _systemIdleStatusChanged, value);
	}

	public static event EventHandler<object> SystemSuspendStatusChanged
	{
		add => Attach(ref _systemSuspendStatusChanged, value);
		remove => Detach(ref _systemSuspendStatusChanged, value);
	}

	public static event EventHandler<object> UserPresenceStatusChanged
	{
		add => Attach(ref _userPresenceStatusChanged, value);
		remove => Detach(ref _userPresenceStatusChanged, value);
	}

	/// <summary>The source of the readings; tests replace it, the default is the platform's.</summary>
	internal static IPowerSource Source
	{
		get
		{
			lock (_gate)
				return _source ??= CreateSource();
		}
		set
		{
			lock (_gate)
			{
				_source = value;
				_last = null;
			}
		}
	}

	internal static void UseSystemSource() => Source = CreateSource();

	/// <summary>Reads the source and raises the events of the values that changed since the last poll.</summary>
	internal static void Poll()
	{
		PowerSnapshot now = Source.Read();
		PowerSnapshot? before;
		lock (_gate)
		{
			before = _last;
			_last = now;
		}
		if (before == null)
			return;
		Raise(_batteryStatusChanged, before.BatteryStatus != now.BatteryStatus);
		Raise(_displayStatusChanged, before.DisplayStatus != now.DisplayStatus);
		Raise(_effectivePowerModeChanged, before.EffectivePowerMode != now.EffectivePowerMode);
		Raise(_energySaverStatusChanged, before.EnergySaverStatus != now.EnergySaverStatus);
		Raise(_powerSourceKindChanged, before.PowerSourceKind != now.PowerSourceKind);
		Raise(_powerSupplyStatusChanged, before.PowerSupplyStatus != now.PowerSupplyStatus);
		Raise(_remainingChargePercentChanged, before.RemainingChargePercent != now.RemainingChargePercent);
		Raise(_remainingDischargeTimeChanged, before.RemainingDischargeTime != now.RemainingDischargeTime);
		Raise(_systemSuspendStatusChanged, before.SystemSuspendStatus != now.SystemSuspendStatus);
		Raise(_userPresenceStatusChanged, before.UserPresenceStatus != now.UserPresenceStatus);
	}

	static void OnNotified(bool idle)
	{
		if (idle)
			_systemIdleStatusChanged?.Invoke(null, new object());
		else
			Poll();
	}

	static void Raise(EventHandler<object>? handler, bool changed)
	{
		if (changed)
			handler?.Invoke(null, new object());
	}

	static PowerSnapshot Read() => Source.Read();

	static void Attach(ref EventHandler<object>? field, EventHandler<object> handler)
	{
		lock (_gate)
		{
			field += handler;
			if (_subscribers++ == 0)
			{
				_last = Source.Read();
				if (Source is IPowerNotifier notifier)
					notifier.Notified += OnNotified;
				_timer = new Timer(_ => Poll(), null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
			}
		}
	}

	static void Detach(ref EventHandler<object>? field, EventHandler<object> handler)
	{
		lock (_gate)
		{
			var before = field;
			field -= handler;
			if (!ReferenceEquals(before, field) && --_subscribers == 0)
			{
				_timer?.Dispose();
				_timer = null;
				if (Source is IPowerNotifier notifier)
					notifier.Notified -= OnNotified;
			}
		}
	}

	static IPowerSource CreateSource()
	{
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			return new WindowsPowerSource();
		if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
			return new MacPowerSource();
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
			return new LinuxPowerSource();
		return new UnknownPowerSource();
	}

	sealed class UnknownPowerSource : IPowerSource
	{
		public PowerSnapshot Read() => new PowerSnapshot();
	}
}
