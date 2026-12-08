using System;
using System.IO;

namespace Microsoft.Windows.System.Power;

/// <summary>
/// The display and session state of a Linux machine, read from the kernel and the session manager: the DPMS state of
/// the connected display connectors (<c>/sys/class/drm/*/dpms</c>) and the state of the login session
/// (<c>/run/systemd/sessions/&lt;id&gt;</c>, written by systemd-logind: "active" when the session is in the
/// foreground).
/// </summary>
static class DisplaySessionReader
{
	/// <summary>
	/// The display state: Off when connected connectors exist and none is on, otherwise On. A machine without
	/// connector information (a container, a virtual display) reports On. Linux has no dimmed state to read.
	/// </summary>
	internal static DisplayStatus Display(string drmRoot)
	{
		bool seen = false;
		try
		{
			if (!Directory.Exists(drmRoot))
				return DisplayStatus.On;
			foreach (var connector in Directory.GetDirectories(drmRoot))
			{
				if (!Text(Path.Combine(connector, "status")).Equals("connected", StringComparison.Ordinal))
					continue;
				var enabled = Text(Path.Combine(connector, "enabled"));
				if (enabled.Length != 0 && enabled != "enabled")
					continue;
				var dpms = Text(Path.Combine(connector, "dpms"));
				if (dpms.Length == 0)
					continue;
				if (dpms.Equals("On", StringComparison.OrdinalIgnoreCase))
					return DisplayStatus.On;
				seen = true;
			}
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
		return seen ? DisplayStatus.Off : DisplayStatus.On;
	}

	/// <summary>
	/// Absent when the session manager says the session is not the active one of its seat (another user's session
	/// is in front, or the session is closing); Present when it is active or the session is unknown.
	/// </summary>
	internal static UserPresenceStatus Presence(string sessionRoot, string? sessionId)
	{
		if (string.IsNullOrEmpty(sessionId))
			return UserPresenceStatus.Present;
		foreach (var line in Text(Path.Combine(sessionRoot, sessionId!)).Split('\n'))
		{
			if (line.StartsWith("STATE=", StringComparison.Ordinal))
			{
				var state = line.Substring(6).Trim();
				return state == "online" || state == "closing" ? UserPresenceStatus.Absent : UserPresenceStatus.Present;
			}
		}
		return UserPresenceStatus.Present;
	}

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
