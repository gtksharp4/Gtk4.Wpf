using System;
using System.Runtime.InteropServices;

namespace Microsoft.Windows.System.Power;

/// <summary>
/// The power setting and suspend/resume notifications of Windows, received through the callback form of
/// <c>RegisterPowerSettingNotification</c> and <c>PowerRegisterSuspendResumeNotification</c> (no window is needed),
/// as the Windows App SDK does. They give <see cref="PowerManager.DisplayStatus"/> (session display state),
/// <see cref="PowerManager.UserPresenceStatus"/> (session user presence), <see cref="PowerManager.SystemSuspendStatus"/>
/// and the system-idle (background task) notification. The registration is made once, on the first read, and lasts
/// for the process.
/// </summary>
static class WindowsPowerNotifications
{
	internal static readonly Guid SessionDisplayStatus = new Guid("2B84C20E-AD23-4ddf-93DB-05FFBD7EFCA5");
	internal static readonly Guid SessionUserPresence = new Guid("3C0F4548-C03F-4c4d-B9F2-237EDE686376");
	internal static readonly Guid IdleBackgroundTask = new Guid("515C31D8-F734-163D-A0FD-11A08C91E8F1");

	const uint DeviceNotifyCallback = 2;
	const uint PowerSettingChange = 0x8013;
	const uint ApmSuspend = 0x4;
	const uint ApmResumeSuspend = 0x7;
	const uint ApmResumeAutomatic = 0x12;

	delegate uint NotifyCallback(IntPtr context, uint type, IntPtr setting);

	static readonly object _gate = new object();
	static readonly NotifyCallback _powerSetting = OnPowerSetting;
	static readonly NotifyCallback _suspendResume = OnSuspendResume;
	static bool _registered;
	static bool _attempted;
	static bool _initialIdleSeen;
	static DisplayStatus _display = DisplayStatus.On;
	static UserPresenceStatus _presence = UserPresenceStatus.Present;
	static SystemSuspendStatus _suspend = SystemSuspendStatus.Uninitialized;

	/// <summary>Raised on the notification thread after a state change; the argument is true for the idle notification.</summary>
	internal static event Action<bool>? Notified;

	/// <summary>True when the registrations were accepted by the system.</summary>
	internal static bool IsRegistered => _registered;

	internal static void Merge(PowerSnapshot snapshot)
	{
		EnsureRegistered();
		lock (_gate)
		{
			snapshot.DisplayStatus = _display;
			snapshot.UserPresenceStatus = _presence;
			snapshot.SystemSuspendStatus = _suspend;
		}
	}

	internal static void EnsureRegistered()
	{
		lock (_gate)
		{
			if (_attempted)
				return;
			_attempted = true;
			try
			{
				bool ok = Subscribe(_powerSetting, SessionDisplayStatus);
				ok &= Subscribe(_powerSetting, SessionUserPresence);
				ok &= Subscribe(_powerSetting, IdleBackgroundTask);
				var parameters = Parameters(_suspendResume);
				ok &= PowerRegisterSuspendResumeNotification(DeviceNotifyCallback, parameters, out _) == 0;
				_registered = ok;
			}
			catch (EntryPointNotFoundException)
			{
				// Before Windows 8 there are no callback registrations: the states stay at their defaults.
			}
			catch (DllNotFoundException)
			{
			}
		}
	}

	/// <summary>Applies one power setting value, as the callback does.</summary>
	internal static void Apply(Guid setting, uint value)
	{
		bool idle = false;
		lock (_gate)
		{
			if (setting == SessionDisplayStatus)
				_display = value switch { 0 => DisplayStatus.Off, 2 => DisplayStatus.Dimmed, _ => DisplayStatus.On };
			else if (setting == SessionUserPresence)
				_presence = value == 0 ? UserPresenceStatus.Present : UserPresenceStatus.Absent;
			else if (setting == IdleBackgroundTask)
				idle = true;
			else
				return;
		}
		Notified?.Invoke(idle);
	}

	/// <summary>Applies one suspend/resume event (the <c>PBT_APM*</c> code), as the callback does.</summary>
	internal static void ApplySuspend(uint power)
	{
		lock (_gate)
		{
			switch (power)
			{
				case ApmSuspend:
					_suspend = SystemSuspendStatus.Entering;
					break;
				case ApmResumeAutomatic:
					_suspend = SystemSuspendStatus.AutoResume;
					break;
				case ApmResumeSuspend:
					_suspend = SystemSuspendStatus.ManualResume;
					break;
				default:
					return;
			}
		}
		Notified?.Invoke(false);
	}

	/// <summary>Puts the state back to its defaults (tests).</summary>
	internal static void Reset()
	{
		lock (_gate)
		{
			_display = DisplayStatus.On;
			_presence = UserPresenceStatus.Present;
			_suspend = SystemSuspendStatus.Uninitialized;
		}
	}

	static uint OnPowerSetting(IntPtr context, uint type, IntPtr setting)
	{
		if (type == PowerSettingChange && setting != IntPtr.Zero)
		{
			// POWERBROADCAST_SETTING: GUID, DWORD DataLength, UCHAR Data[].
			var guid = Marshal.PtrToStructure<Guid>(setting);
			int length = Marshal.ReadInt32(setting, 16);
			uint value = length >= 4 ? (uint)Marshal.ReadInt32(setting, 20) : 0;
			// The system reports the current idle value right after registration: not a transition.
			if (guid == IdleBackgroundTask && !_initialIdleSeen)
			{
				_initialIdleSeen = true;
				return 0;
			}
			Apply(guid, value);
		}
		return 0;
	}

	static uint OnSuspendResume(IntPtr context, uint type, IntPtr setting)
	{
		ApplySuspend(type);
		return 0;
	}

	static bool Subscribe(NotifyCallback callback, Guid setting) =>
		RegisterPowerSettingNotification(Parameters(callback), ref setting, DeviceNotifyCallback) != IntPtr.Zero;

	// DEVICE_NOTIFY_SUBSCRIBE_PARAMETERS { Callback, Context }, kept for the life of the process.
	static IntPtr Parameters(NotifyCallback callback)
	{
		var memory = Marshal.AllocHGlobal(IntPtr.Size * 2);
		Marshal.WriteIntPtr(memory, Marshal.GetFunctionPointerForDelegate(callback));
		Marshal.WriteIntPtr(memory, IntPtr.Size, IntPtr.Zero);
		return memory;
	}

	[DllImport("user32.dll", SetLastError = true)]
	static extern IntPtr RegisterPowerSettingNotification(IntPtr recipient, ref Guid setting, uint flags);

	[DllImport("powrprof.dll")]
	static extern uint PowerRegisterSuspendResumeNotification(uint flags, IntPtr recipient, out IntPtr handle);
}
