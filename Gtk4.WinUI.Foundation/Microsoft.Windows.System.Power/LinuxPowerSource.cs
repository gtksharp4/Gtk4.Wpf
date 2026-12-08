using System;
using System.Globalization;
using System.IO;

namespace Microsoft.Windows.System.Power;

/// <summary>
/// Linux: <c>/sys/class/power_supply</c> for the battery and the mains supply, and the ACPI platform profile
/// for the power mode. Batteries of peripherals (<c>scope</c> = Device) are ignored.
/// </summary>
sealed class LinuxPowerSource : IPowerSource
{
	readonly string _supplyRoot;
	readonly string _profileFile;
	readonly string _drmRoot;
	readonly string _sessionRoot;
	readonly string? _sessionId;

	public LinuxPowerSource(string supplyRoot = "/sys/class/power_supply",
		string profileFile = "/sys/firmware/acpi/platform_profile", string drmRoot = "/sys/class/drm",
		string sessionRoot = "/run/systemd/sessions", string? sessionId = null)
	{
		_supplyRoot = supplyRoot;
		_profileFile = profileFile;
		_drmRoot = drmRoot;
		_sessionRoot = sessionRoot;
		_sessionId = sessionId ?? Environment.GetEnvironmentVariable("XDG_SESSION_ID");
	}

	public PowerSnapshot Read()
	{
		bool mainsOnline = false;
		bool mainsKnown = false;
		string? batteryDirectory = null;
		if (Directory.Exists(_supplyRoot))
		{
			foreach (var directory in Directory.GetDirectories(_supplyRoot))
			{
				string type = Text(Path.Combine(directory, "type"));
				if (type == "Battery")
				{
					if (batteryDirectory == null && Text(Path.Combine(directory, "scope")) != "Device")
						batteryDirectory = directory;
				}
				else if (type == "Mains" || type.StartsWith("USB", StringComparison.Ordinal))
				{
					mainsKnown = true;
					mainsOnline |= Text(Path.Combine(directory, "online")) == "1";
				}
			}
		}
		var snapshot = new PowerSnapshot
		{
			EffectivePowerMode = Mode(Text(_profileFile)),
			DisplayStatus = DisplaySessionReader.Display(_drmRoot),
			UserPresenceStatus = DisplaySessionReader.Presence(_sessionRoot, _sessionId),
		};
		if (snapshot.EffectivePowerMode == EffectivePowerMode.BatterySaver)
			snapshot.EnergySaverStatus = EnergySaverStatus.On;
		else if (File.Exists(_profileFile))
			snapshot.EnergySaverStatus = EnergySaverStatus.Off;
		if (batteryDirectory == null)
		{
			// A machine without a battery runs on the mains.
			snapshot.PowerSourceKind = mainsKnown && !mainsOnline ? PowerSourceKind.DC : PowerSourceKind.AC;
			snapshot.PowerSupplyStatus = snapshot.PowerSourceKind == PowerSourceKind.AC
				? PowerSupplyStatus.Adequate : PowerSupplyStatus.NotPresent;
			return snapshot;
		}
		string status = Text(Path.Combine(batteryDirectory, "status"));
		bool onAc = mainsKnown ? mainsOnline : status != "Discharging";
		snapshot.PowerSourceKind = onAc ? PowerSourceKind.AC : PowerSourceKind.DC;
		snapshot.PowerSupplyStatus = onAc ? PowerSupplyStatus.Adequate : PowerSupplyStatus.NotPresent;
		snapshot.BatteryStatus = status switch
		{
			"Charging" => BatteryStatus.Charging,
			"Discharging" => BatteryStatus.Discharging,
			"Full" or "Not charging" => BatteryStatus.Idle,
			_ => onAc ? BatteryStatus.Idle : BatteryStatus.Discharging,
		};
		if (Number(Path.Combine(batteryDirectory, "capacity")) is { } capacity)
			snapshot.RemainingChargePercent = (int)Math.Max(0, Math.Min(100, capacity));
		if (snapshot.BatteryStatus == BatteryStatus.Discharging)
		{
			var remaining = DischargeTime(batteryDirectory);
			if (remaining != null)
				snapshot.RemainingDischargeTime = remaining.Value;
		}
		return snapshot;
	}

	static TimeSpan? DischargeTime(string directory)
	{
		if (Number(Path.Combine(directory, "time_to_empty_now")) is { } seconds && seconds > 0)
			return TimeSpan.FromSeconds(seconds);
		foreach (var (now, rate) in new[] { ("energy_now", "power_now"), ("charge_now", "current_now") })
		{
			var left = Number(Path.Combine(directory, now));
			var draw = Number(Path.Combine(directory, rate));
			if (left != null && draw != null && draw > 0)
				return TimeSpan.FromHours(left.Value / draw.Value);
		}
		return null;
	}

	static EffectivePowerMode Mode(string profile) => profile switch
	{
		"low-power" or "quiet" or "cool" => EffectivePowerMode.BatterySaver,
		"performance" => EffectivePowerMode.HighPerformance,
		_ => EffectivePowerMode.Balanced,
	};

	static double? Number(string file) =>
		double.TryParse(Text(file), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

	static string Text(string file)
	{
		try
		{
			return File.Exists(file) ? File.ReadAllText(file).Trim() : string.Empty;
		}
		catch (IOException)
		{
			return string.Empty;
		}
		catch (UnauthorizedAccessException)
		{
			return string.Empty;
		}
	}
}
