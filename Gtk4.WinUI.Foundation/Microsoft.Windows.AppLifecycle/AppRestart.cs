using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using global::Windows.ApplicationModel.Core;

namespace Microsoft.Windows.AppLifecycle;

/// <summary>
/// <see cref="AppInstance.Restart"/>: starts the program again with the given command line and ends this process, as
/// the Windows App Runtime does (it also ends the process on success, so the method returns only when it did not
/// restart). Which of the failure reasons applies (another user's session, a restart already pending, not the
/// foreground app) is not something GTK or the operating system tells a plain process, so every failure to start the
/// program is <see cref="AppRestartFailureReason.Other"/>.
/// </summary>
static class AppRestart
{
	/// <summary>Starts a program: the file and its command line. False when it could not be started.</summary>
	internal static Func<string, string, bool> Launch { get; set; } = StartProcess;

	/// <summary>Ends the process with an exit code.</summary>
	internal static Action<int> Terminate { get; set; } = code => Environment.Exit(code);

	internal static AppRestartFailureReason Restart(string? arguments)
	{
		var command = Command(ProcessPath(), EntryAssemblyPath(), arguments);
		if (command == null)
			return AppRestartFailureReason.Other;
		// The restarted process asks for the instance key at startup: give ours up first so it does not find an
		// owner that is about to disappear.
		var current = AppInstance.GetCurrent();
		string key = current.Key;
		bool held = current.IsKeyHeld;
		if (held)
			current.UnregisterKey();
		if (!Launch(command.Value.File, command.Value.Arguments))
		{
			if (held)
				AppInstance.FindOrRegisterForKey(key);
			return AppRestartFailureReason.Other;
		}
		Terminate(0);
		return AppRestartFailureReason.Other;
	}

	/// <summary>
	/// The program and command line that start this app again: the executable itself, or the <c>dotnet</c> host with
	/// the entry assembly when the process runs under it. Null when the process path is unknown.
	/// </summary>
	internal static (string File, string Arguments)? Command(string? processPath, string? entryAssembly, string? arguments)
	{
		if (string.IsNullOrEmpty(processPath))
			return null;
		string tail = string.IsNullOrEmpty(arguments) ? string.Empty : arguments!;
		bool host = string.Equals(Path.GetFileNameWithoutExtension(processPath), "dotnet", StringComparison.OrdinalIgnoreCase);
		if (!host)
			return (processPath!, tail);
		if (string.IsNullOrEmpty(entryAssembly))
			return null;
		string assembly = "\"" + entryAssembly + "\"";
		return (processPath!, tail.Length == 0 ? assembly : assembly + " " + tail);
	}

	static string? ProcessPath()
	{
		try
		{
			using var process = Process.GetCurrentProcess();
			return process.MainModule?.FileName;
		}
		catch (Win32Exception)
		{
			return null;
		}
	}

	static string? EntryAssemblyPath()
	{
		var location = global::System.Reflection.Assembly.GetEntryAssembly()?.Location;
		return string.IsNullOrEmpty(location) ? null : location;
	}

	static bool StartProcess(string file, string arguments)
	{
		try
		{
			using var process = Process.Start(new ProcessStartInfo(file, arguments) { UseShellExecute = false });
			return process != null;
		}
		catch (Win32Exception)
		{
			return false;
		}
		catch (InvalidOperationException)
		{
			return false;
		}
	}
}
