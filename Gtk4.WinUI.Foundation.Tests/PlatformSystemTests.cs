using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Windows.System;
using Microsoft.Windows.System.Power;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>The environment manager over a fake store and over the process, and the power manager over fake sources.</summary>
public sealed class PlatformSystemTests : IDisposable
{
	sealed class FakeStore : IEnvironmentStore
	{
		public Dictionary<string, string> Values { get; } = new Dictionary<string, string>();

		public IReadOnlyDictionary<string, string> GetAll() => new Dictionary<string, string>(Values);

		public string? Get(string name) => Values.TryGetValue(name, out var value) ? value : null;

		public void Set(string name, string? value)
		{
			if (value == null)
				Values.Remove(name);
			else
				Values[name] = value;
		}
	}

	sealed class FakeSource : IPowerSource
	{
		public PowerSnapshot Next { get; set; } = new PowerSnapshot();

		public PowerSnapshot Read() => Next;
	}

	static readonly string Separator = Path.PathSeparator.ToString();

	public void Dispose() => PowerManager.UseSystemSource();

	[Fact]
	public void A_variable_reads_back_and_the_empty_value_removes_it()
	{
		var store = new FakeStore();
		var manager = new EnvironmentManager(EnvironmentVariableTarget.User, store);
		Assert.Equal(string.Empty, manager.GetEnvironmentVariable("GTK4_WINUI_VAR"));
		manager.SetEnvironmentVariable("GTK4_WINUI_VAR", "value");
		Assert.Equal("value", manager.GetEnvironmentVariable("GTK4_WINUI_VAR"));
		Assert.Equal("value", manager.GetEnvironmentVariables()["GTK4_WINUI_VAR"]);
		manager.SetEnvironmentVariable("GTK4_WINUI_VAR", string.Empty);
		Assert.DoesNotContain("GTK4_WINUI_VAR", manager.GetEnvironmentVariables().Keys);
		Assert.False(manager.AreChangesTracked);
	}

	[Fact]
	public void Names_must_be_valid()
	{
		var manager = new EnvironmentManager(EnvironmentVariableTarget.User, new FakeStore());
		Assert.Throws<ArgumentException>(() => manager.GetEnvironmentVariable(string.Empty));
		Assert.Throws<ArgumentException>(() => manager.SetEnvironmentVariable("A=B", "x"));
	}

	[Fact]
	public void The_path_gains_an_entry_once_and_loses_it_by_name()
	{
		var store = new FakeStore();
		store.Values["PATH"] = "one" + Separator + "two";
		var manager = new EnvironmentManager(EnvironmentVariableTarget.User, store);
		manager.AppendToPath("three");
		manager.AppendToPath("three");
		Assert.Equal("one" + Separator + "two" + Separator + "three", store.Values["PATH"]);
		manager.RemoveFromPath("one");
		manager.RemoveFromPath("absent");
		Assert.Equal("two" + Separator + "three", store.Values["PATH"]);
		manager.RemoveFromPath("two");
		manager.RemoveFromPath("three");
		Assert.DoesNotContain("PATH", store.Values.Keys);
		Assert.Throws<ArgumentException>(() => manager.AppendToPath(" "));
		Assert.Throws<ArgumentException>(() => manager.AppendToPath("a" + Separator + "b"));
	}

	[Fact]
	public void Executable_extensions_edit_PATHEXT()
	{
		var store = new FakeStore();
		store.Values["PATHEXT"] = ".EXE";
		var manager = new EnvironmentManager(EnvironmentVariableTarget.Machine, store);
		manager.AddExecutableFileExtension(".PY");
		manager.AddExecutableFileExtension(".PY");
		Assert.Equal(".EXE" + Separator + ".PY", store.Values["PATHEXT"]);
		manager.RemoveExecutableFileExtension(".EXE");
		Assert.Equal(".PY", store.Values["PATHEXT"]);
	}

	[Fact]
	public void The_process_scope_changes_the_real_environment_and_restores_it()
	{
		const string name = "GTK4_WINUI_ENVMANAGER_TEST";
		var manager = EnvironmentManager.GetForProcess();
		try
		{
			manager.SetEnvironmentVariable(name, "set");
			Assert.Equal("set", Environment.GetEnvironmentVariable(name));
			Assert.Equal("set", manager.GetEnvironmentVariable(name));
			Assert.Equal("set", manager.GetEnvironmentVariables()[name]);
		}
		finally
		{
			Environment.SetEnvironmentVariable(name, null);
		}
		Assert.Equal(string.Empty, manager.GetEnvironmentVariable(name));
	}

	[Fact]
	public void The_user_and_machine_scopes_exist_on_Windows_only()
	{
		Assert.Equal(OperatingSystem.IsWindows(), EnvironmentManager.IsSupported);
		if (OperatingSystem.IsWindows())
		{
			Assert.NotEmpty(EnvironmentManager.GetForUser().GetEnvironmentVariables());
			Assert.NotEmpty(EnvironmentManager.GetForMachine().GetEnvironmentVariables());
			return;
		}
		Assert.Throws<PlatformNotSupportedException>(() => EnvironmentManager.GetForUser().GetEnvironmentVariables());
		Assert.Throws<PlatformNotSupportedException>(
			() => EnvironmentManager.GetForMachine().SetEnvironmentVariable("A", "b"));
	}

	[Fact]
	public void Windows_status_maps_to_the_power_values()
	{
		var battery = WindowsPowerSource.Map(0, 1, 42, 1, 3600, Guid.Empty);
		Assert.Equal(PowerSourceKind.DC, battery.PowerSourceKind);
		Assert.Equal(PowerSupplyStatus.NotPresent, battery.PowerSupplyStatus);
		Assert.Equal(BatteryStatus.Discharging, battery.BatteryStatus);
		Assert.Equal(42, battery.RemainingChargePercent);
		Assert.Equal(TimeSpan.FromHours(1), battery.RemainingDischargeTime);
		Assert.Equal(EnergySaverStatus.On, battery.EnergySaverStatus);

		var charging = WindowsPowerSource.Map(1, 8 | 1, 90, 0, uint.MaxValue, new Guid("ded574b5-45a0-4f42-8737-46345c09c238"));
		Assert.Equal(BatteryStatus.Charging, charging.BatteryStatus);
		Assert.Equal(PowerSourceKind.AC, charging.PowerSourceKind);
		Assert.Equal(PowerSupplyStatus.Adequate, charging.PowerSupplyStatus);
		Assert.Equal(TimeSpan.MaxValue, charging.RemainingDischargeTime);
		Assert.Equal(EffectivePowerMode.HighPerformance, charging.EffectivePowerMode);
		Assert.Equal(EnergySaverStatus.Off, charging.EnergySaverStatus);

		var full = WindowsPowerSource.Map(1, 1, 100, 0, uint.MaxValue, Guid.Empty);
		Assert.Equal(BatteryStatus.Idle, full.BatteryStatus);
		Assert.Equal(EffectivePowerMode.Balanced, full.EffectivePowerMode);

		var desktop = WindowsPowerSource.Map(1, 128, 255, 0, uint.MaxValue, new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a"));
		Assert.Equal(BatteryStatus.NotPresent, desktop.BatteryStatus);
		Assert.Equal(100, desktop.RemainingChargePercent);
		Assert.Equal(EffectivePowerMode.BatterySaver, desktop.EffectivePowerMode);
		Assert.Equal(PowerSourceKind.AC, WindowsPowerSource.Map(255, 255, 255, 0, uint.MaxValue, Guid.Empty).PowerSourceKind);
	}

	[Fact]
	public void The_Linux_source_reads_the_battery_and_the_mains_from_sysfs()
	{
		string root = Directory.CreateTempSubdirectory("power").FullName;
		try
		{
			string supply = Path.Combine(root, "power_supply");
			Write(supply, "AC", "type", "Mains");
			Write(supply, "AC", "online", "0");
			Write(supply, "BAT0", "type", "Battery");
			Write(supply, "BAT0", "status", "Discharging");
			Write(supply, "BAT0", "capacity", "55");
			Write(supply, "BAT0", "energy_now", "30000000");
			Write(supply, "BAT0", "power_now", "15000000");
			Write(supply, "mouse", "type", "Battery");
			Write(supply, "mouse", "scope", "Device");
			Write(supply, "mouse", "capacity", "5");
			string profile = Path.Combine(root, "platform_profile");
			File.WriteAllText(profile, "low-power\n");
			var snapshot = new LinuxPowerSource(supply, profile).Read();
			Assert.Equal(BatteryStatus.Discharging, snapshot.BatteryStatus);
			Assert.Equal(PowerSourceKind.DC, snapshot.PowerSourceKind);
			Assert.Equal(PowerSupplyStatus.NotPresent, snapshot.PowerSupplyStatus);
			Assert.Equal(55, snapshot.RemainingChargePercent);
			Assert.Equal(TimeSpan.FromHours(2), snapshot.RemainingDischargeTime);
			Assert.Equal(EffectivePowerMode.BatterySaver, snapshot.EffectivePowerMode);
			Assert.Equal(EnergySaverStatus.On, snapshot.EnergySaverStatus);

			File.WriteAllText(Path.Combine(supply, "AC", "online"), "1");
			File.WriteAllText(Path.Combine(supply, "BAT0", "status"), "Charging");
			File.WriteAllText(profile, "performance");
			snapshot = new LinuxPowerSource(supply, profile).Read();
			Assert.Equal(BatteryStatus.Charging, snapshot.BatteryStatus);
			Assert.Equal(PowerSourceKind.AC, snapshot.PowerSourceKind);
			Assert.Equal(PowerSupplyStatus.Adequate, snapshot.PowerSupplyStatus);
			Assert.Equal(TimeSpan.MaxValue, snapshot.RemainingDischargeTime);
			Assert.Equal(EffectivePowerMode.HighPerformance, snapshot.EffectivePowerMode);
			Assert.Equal(EnergySaverStatus.Off, snapshot.EnergySaverStatus);

			File.WriteAllText(Path.Combine(supply, "BAT0", "status"), "Full");
			Assert.Equal(BatteryStatus.Idle, new LinuxPowerSource(supply, profile).Read().BatteryStatus);
		}
		finally
		{
			Directory.Delete(root, true);
		}
	}

	[Fact]
	public void A_Linux_machine_without_a_battery_runs_on_the_mains_and_reports_no_battery()
	{
		string root = Directory.CreateTempSubdirectory("power").FullName;
		try
		{
			var snapshot = new LinuxPowerSource(Path.Combine(root, "missing"), Path.Combine(root, "profile")).Read();
			Assert.Equal(BatteryStatus.NotPresent, snapshot.BatteryStatus);
			Assert.Equal(PowerSourceKind.AC, snapshot.PowerSourceKind);
			Assert.Equal(100, snapshot.RemainingChargePercent);
			Assert.Equal(TimeSpan.MaxValue, snapshot.RemainingDischargeTime);
			Assert.Equal(EnergySaverStatus.Disabled, snapshot.EnergySaverStatus);
			Assert.Equal(EffectivePowerMode.Balanced, snapshot.EffectivePowerMode);
		}
		finally
		{
			Directory.Delete(root, true);
		}
	}

	static void Write(string supply, string name, string file, string text)
	{
		Directory.CreateDirectory(Path.Combine(supply, name));
		File.WriteAllText(Path.Combine(supply, name, file), text + "\n");
	}

	[Fact]
	public void The_power_manager_reads_its_source()
	{
		PowerManager.Source = new FakeSource
		{
			Next = new PowerSnapshot
			{
				BatteryStatus = BatteryStatus.Charging,
				RemainingChargePercent = 73,
				PowerSourceKind = PowerSourceKind.DC,
				EffectivePowerMode = EffectivePowerMode.BetterBattery,
			},
		};
		Assert.Equal(BatteryStatus.Charging, PowerManager.BatteryStatus);
		Assert.Equal(73, PowerManager.RemainingChargePercent);
		Assert.Equal(PowerSourceKind.DC, PowerManager.PowerSourceKind);
		Assert.Equal(EffectivePowerMode.BetterBattery, PowerManager.EffectivePowerMode2);
		Assert.Equal(EffectivePowerMode.BetterBattery, PowerManager.EffectivePowerMode.AsTask().GetAwaiter().GetResult());
	}

	[Fact]
	public void A_poll_raises_the_events_of_the_values_that_changed_and_no_others()
	{
		var source = new FakeSource();
		PowerManager.Source = source;
		var raised = new List<string>();
		EventHandler<object> battery = (_, _) => raised.Add("battery");
		EventHandler<object> percent = (_, _) => raised.Add("percent");
		EventHandler<object> kind = (_, _) => raised.Add("kind");
		PowerManager.BatteryStatusChanged += battery;
		PowerManager.RemainingChargePercentChanged += percent;
		PowerManager.PowerSourceKindChanged += kind;
		try
		{
			PowerManager.Poll();
			Assert.Empty(raised);
			source.Next = new PowerSnapshot { BatteryStatus = BatteryStatus.Discharging, RemainingChargePercent = 80 };
			PowerManager.Poll();
			Assert.Equal(new[] { "battery", "percent" }, raised.OrderBy(r => r).ToArray());
			raised.Clear();
			PowerManager.Poll();
			Assert.Empty(raised);
			PowerManager.BatteryStatusChanged -= battery;
			source.Next = new PowerSnapshot { BatteryStatus = BatteryStatus.Idle, RemainingChargePercent = 80 };
			PowerManager.Poll();
			Assert.Empty(raised);
		}
		finally
		{
			PowerManager.BatteryStatusChanged -= battery;
			PowerManager.RemainingChargePercentChanged -= percent;
			PowerManager.PowerSourceKindChanged -= kind;
		}
	}

	[Fact]
	public void The_real_system_gives_values_in_range()
	{
		PowerManager.UseSystemSource();
		Assert.InRange(PowerManager.RemainingChargePercent, 0, 100);
		Assert.True(Enum.IsDefined(PowerManager.BatteryStatus));
		Assert.True(Enum.IsDefined(PowerManager.EffectivePowerMode2));
		Assert.True(PowerManager.RemainingDischargeTime > TimeSpan.Zero);
		Assert.Equal(DisplayStatus.On, PowerManager.DisplayStatus);
		Assert.Equal(UserPresenceStatus.Present, PowerManager.UserPresenceStatus);
		Assert.Equal(SystemSuspendStatus.Uninitialized, PowerManager.SystemSuspendStatus);
		if (PowerManager.BatteryStatus == BatteryStatus.NotPresent)
			Assert.Equal(100, PowerManager.RemainingChargePercent);
	}
}
