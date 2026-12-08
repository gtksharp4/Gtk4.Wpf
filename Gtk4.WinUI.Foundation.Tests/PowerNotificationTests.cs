using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Windows.System.Power;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>
/// The display, user presence, suspend and idle states of <see cref="PowerManager"/>: the Windows notification
/// mapping (driven the way the callbacks drive it), the Linux sysfs and session readers over fake trees, and the
/// registration with the real Windows system.
/// </summary>
public sealed class PowerNotificationTests : IDisposable
{
	/// <summary>A source whose notifier state is the Windows one, without the Windows readings.</summary>
	sealed class NotifierSource : IPowerSource, IPowerNotifier
	{
		public event Action<bool>? Notified
		{
			add => WindowsPowerNotifications.Notified += value;
			remove => WindowsPowerNotifications.Notified -= value;
		}

		public PowerSnapshot Read()
		{
			var snapshot = new PowerSnapshot();
			WindowsPowerNotifications.Merge(snapshot);
			return snapshot;
		}
	}

	public PowerNotificationTests() => WindowsPowerNotifications.Reset();

	public void Dispose()
	{
		WindowsPowerNotifications.Reset();
		PowerManager.UseSystemSource();
	}

	[Fact]
	public void The_session_display_setting_maps_to_the_display_status_and_raises_the_event()
	{
		PowerManager.Source = new NotifierSource();
		var raised = new List<DisplayStatus>();
		EventHandler<object> handler = (_, _) => raised.Add(PowerManager.DisplayStatus);
		PowerManager.DisplayStatusChanged += handler;
		try
		{
			Assert.Equal(DisplayStatus.On, PowerManager.DisplayStatus);
			WindowsPowerNotifications.Apply(WindowsPowerNotifications.SessionDisplayStatus, 0);
			WindowsPowerNotifications.Apply(WindowsPowerNotifications.SessionDisplayStatus, 2);
			WindowsPowerNotifications.Apply(WindowsPowerNotifications.SessionDisplayStatus, 1);
			Assert.Equal(new[] { DisplayStatus.Off, DisplayStatus.Dimmed, DisplayStatus.On }, raised);
		}
		finally
		{
			PowerManager.DisplayStatusChanged -= handler;
		}
	}

	[Fact]
	public void The_session_presence_setting_maps_to_the_user_presence_status()
	{
		PowerManager.Source = new NotifierSource();
		int raised = 0;
		EventHandler<object> handler = (_, _) => raised++;
		PowerManager.UserPresenceStatusChanged += handler;
		try
		{
			WindowsPowerNotifications.Apply(WindowsPowerNotifications.SessionUserPresence, 1);
			Assert.Equal(UserPresenceStatus.Absent, PowerManager.UserPresenceStatus);
			WindowsPowerNotifications.Apply(WindowsPowerNotifications.SessionUserPresence, 2);
			Assert.Equal(1, raised);
			WindowsPowerNotifications.Apply(WindowsPowerNotifications.SessionUserPresence, 0);
			Assert.Equal(UserPresenceStatus.Present, PowerManager.UserPresenceStatus);
			Assert.Equal(2, raised);
		}
		finally
		{
			PowerManager.UserPresenceStatusChanged -= handler;
		}
	}

	[Fact]
	public void Suspend_and_resume_events_set_the_suspend_status_in_order()
	{
		PowerManager.Source = new NotifierSource();
		var seen = new List<SystemSuspendStatus>();
		EventHandler<object> handler = (_, _) => seen.Add(PowerManager.SystemSuspendStatus);
		PowerManager.SystemSuspendStatusChanged += handler;
		try
		{
			Assert.Equal(SystemSuspendStatus.Uninitialized, PowerManager.SystemSuspendStatus);
			WindowsPowerNotifications.ApplySuspend(0x4);
			WindowsPowerNotifications.ApplySuspend(0x12);
			WindowsPowerNotifications.ApplySuspend(0x7);
			WindowsPowerNotifications.ApplySuspend(0x99);
			Assert.Equal(
				new[] { SystemSuspendStatus.Entering, SystemSuspendStatus.AutoResume, SystemSuspendStatus.ManualResume },
				seen);
		}
		finally
		{
			PowerManager.SystemSuspendStatusChanged -= handler;
		}
	}

	[Fact]
	public void The_idle_background_task_setting_raises_only_the_idle_event()
	{
		PowerManager.Source = new NotifierSource();
		int idle = 0;
		int display = 0;
		EventHandler<object> onIdle = (_, _) => idle++;
		EventHandler<object> onDisplay = (_, _) => display++;
		PowerManager.SystemIdleStatusChanged += onIdle;
		PowerManager.DisplayStatusChanged += onDisplay;
		try
		{
			WindowsPowerNotifications.Apply(WindowsPowerNotifications.IdleBackgroundTask, 1);
			WindowsPowerNotifications.Apply(Guid.NewGuid(), 1);
			Assert.Equal(1, idle);
			Assert.Equal(0, display);
		}
		finally
		{
			PowerManager.SystemIdleStatusChanged -= onIdle;
			PowerManager.DisplayStatusChanged -= onDisplay;
		}
	}

	[Fact]
	public void Without_subscribers_a_notification_still_updates_the_values()
	{
		PowerManager.Source = new NotifierSource();
		WindowsPowerNotifications.Apply(WindowsPowerNotifications.SessionDisplayStatus, 0);
		Assert.Equal(DisplayStatus.Off, PowerManager.DisplayStatus);
	}

	[Fact]
	public void The_real_windows_system_accepts_the_notification_registrations()
	{
		Assert.SkipUnless(OperatingSystem.IsWindows(), "The power notifications are the Windows ones.");
		WindowsPowerNotifications.EnsureRegistered();
		Assert.True(WindowsPowerNotifications.IsRegistered);
		PowerManager.Source = new WindowsPowerSource();
		Assert.True(Enum.IsDefined(PowerManager.DisplayStatus));
		Assert.True(Enum.IsDefined(PowerManager.UserPresenceStatus));
	}

	[Fact]
	public void Linux_display_status_follows_the_dpms_state_of_the_enabled_connected_connectors()
	{
		var root = Directory.CreateTempSubdirectory().FullName;
		try
		{
			Assert.Equal(DisplayStatus.On, DisplaySessionReader.Display(Path.Combine(root, "missing")));
			Assert.Equal(DisplayStatus.On, DisplaySessionReader.Display(root));
			Connector(root, "card0-eDP-1", "connected", "enabled", "Off");
			Assert.Equal(DisplayStatus.Off, DisplaySessionReader.Display(root));
			// A connected but disabled connector is not a display in use, and a disconnected one is nothing.
			Connector(root, "card0-HDMI-A-1", "connected", "disabled", "On");
			Connector(root, "card0-DP-1", "disconnected", "disabled", "On");
			Assert.Equal(DisplayStatus.Off, DisplaySessionReader.Display(root));
			Connector(root, "card0-DP-2", "connected", "enabled", "On");
			Assert.Equal(DisplayStatus.On, DisplaySessionReader.Display(root));
		}
		finally
		{
			Directory.Delete(root, true);
		}
	}

	[Fact]
	public void Linux_user_presence_is_absent_while_the_session_is_not_the_active_one()
	{
		var root = Directory.CreateTempSubdirectory().FullName;
		try
		{
			File.WriteAllText(Path.Combine(root, "2"), "UID=1000\nSTATE=active\nREMOTE=0\n");
			File.WriteAllText(Path.Combine(root, "3"), "UID=1000\nSTATE=online\n");
			File.WriteAllText(Path.Combine(root, "4"), "UID=1000\nSTATE=closing\n");
			Assert.Equal(UserPresenceStatus.Present, DisplaySessionReader.Presence(root, "2"));
			Assert.Equal(UserPresenceStatus.Absent, DisplaySessionReader.Presence(root, "3"));
			Assert.Equal(UserPresenceStatus.Absent, DisplaySessionReader.Presence(root, "4"));
			Assert.Equal(UserPresenceStatus.Present, DisplaySessionReader.Presence(root, "9"));
			Assert.Equal(UserPresenceStatus.Present, DisplaySessionReader.Presence(root, null));
		}
		finally
		{
			Directory.Delete(root, true);
		}
	}

	[Fact]
	public void The_linux_source_reports_the_display_and_session_in_its_snapshot()
	{
		var root = Directory.CreateTempSubdirectory().FullName;
		try
		{
			var drm = Path.Combine(root, "drm");
			var sessions = Path.Combine(root, "sessions");
			Directory.CreateDirectory(sessions);
			Connector(drm, "card0-eDP-1", "connected", "enabled", "Off");
			File.WriteAllText(Path.Combine(sessions, "7"), "STATE=online\n");
			var snapshot = new LinuxPowerSource(Path.Combine(root, "none"), Path.Combine(root, "profile"), drm, sessions, "7")
				.Read();
			Assert.Equal(DisplayStatus.Off, snapshot.DisplayStatus);
			Assert.Equal(UserPresenceStatus.Absent, snapshot.UserPresenceStatus);
		}
		finally
		{
			Directory.Delete(root, true);
		}
	}

	static void Connector(string root, string name, string status, string enabled, string dpms)
	{
		var directory = Path.Combine(root, name);
		Directory.CreateDirectory(directory);
		File.WriteAllText(Path.Combine(directory, "status"), status + "\n");
		File.WriteAllText(Path.Combine(directory, "enabled"), enabled + "\n");
		File.WriteAllText(Path.Combine(directory, "dpms"), dpms + "\n");
	}
}
