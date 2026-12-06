using System;
using System.Collections.Generic;
using System.Linq;
using Windows.ApplicationModel.Activation;
using Windows.Storage;

namespace Microsoft.Windows.AppLifecycle;

/// <summary>
/// The kind markers of the command lines that <see cref="ActivationRegistrationManager"/> registers, and their parser.
/// A process started through a registration finds its marker as the first argument: <c>----ms-protocol:&lt;uri&gt;</c>
/// (the form the Windows App Runtime uses), <c>----ms-file</c> followed by the paths, or <c>----ms-startup:&lt;id&gt;</c>.
/// </summary>
static class ActivationMarkers
{
	public const string Protocol = "----ms-protocol:";
	public const string File = "----ms-file";
	public const string Startup = "----ms-startup:";

	public static string ProtocolArgument(string uriPlaceholder) => Protocol + uriPlaceholder;

	public static string StartupArgument(string taskId) => Startup + taskId;

	/// <summary>
	/// Turns the arguments (without the program name) into the activation they carry; a command line without a
	/// recognisable marker is a launch with the arguments as they are.
	/// </summary>
	public static AppActivationArguments Parse(IReadOnlyList<string> args, Func<string, string> quote)
	{
		if (args.Count > 0)
		{
			string first = args[0];
			if (first.StartsWith(Protocol, StringComparison.Ordinal)
				&& Uri.TryCreate(first.Substring(Protocol.Length), UriKind.Absolute, out var uri))
				return new AppActivationArguments(ExtendedActivationKind.Protocol, new ProtocolActivatedEventArgs(uri));
			if (first == File && args.Count > 1)
			{
				var files = args.Skip(1).Select(p => (IStorageItem)new StorageFile(p)).ToList();
				return new AppActivationArguments(ExtendedActivationKind.File, new FileActivatedEventArgs(files, "open"));
			}
			if (first.StartsWith(Startup, StringComparison.Ordinal) && first.Length > Startup.Length)
				return new AppActivationArguments(ExtendedActivationKind.StartupTask,
					new StartupTaskActivatedEventArgs(first.Substring(Startup.Length)));
		}
		return new AppActivationArguments(ExtendedActivationKind.Launch,
			new LaunchActivatedEventArgs(string.Join(" ", args.Select(quote))));
	}
}
