using System;
using System.IO;
using Windows.ApplicationModel.Activation;
using Windows.Storage;

namespace Windows.UI.Xaml;

/// <summary>
/// The persisted marker behind <c>LaunchActivatedEventArgs.PreviousExecutionState</c>: one word in a layer-private folder
/// next to the app's LocalState. A run writes Running when it starts and its end state when it ends, so a run that never got to write one
/// (a crash, a kill) reads as NotRunning at the next launch. A suspension that ended the process (last window closed,
/// session end) reads as ClosedByUser, a session end (SIGTERM, SIGHUP) as Terminated.
/// </summary>
static class ExecutionStateStore
{
	const string Running = "Running";

	/// <summary>Test seam: the marker file; null keeps it in the layer folder next to LocalState.</summary>
	internal static string? PathOverride { get; set; }

	/// <summary>Reads the state the last run ended in and marks this run as running.</summary>
	public static ApplicationExecutionState Begin()
	{
		var state = ApplicationExecutionState.NotRunning;
		try
		{
			string path = FilePath();
			if (File.Exists(path))
			{
				var text = File.ReadAllText(path).Trim();
				if (Enum.TryParse(text, out ApplicationExecutionState parsed)
					&& parsed is ApplicationExecutionState.Terminated or ApplicationExecutionState.ClosedByUser)
					state = parsed;
			}
			Write(path, Running);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
		}
		return state;
	}

	/// <summary>Records how this run ended.</summary>
	public static void End(ApplicationExecutionState state)
	{
		try
		{
			Write(FilePath(), state.ToString());
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
		}
	}

	static string FilePath() =>
		PathOverride ?? Path.Combine(
			Path.GetDirectoryName(ApplicationData.Current.LocalFolder.Path.TrimEnd(Path.DirectorySeparatorChar))!,
			"Gtk4", "execution-state.txt");

	static void Write(string path, string text)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, text);
	}
}
