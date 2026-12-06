using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Microsoft.Windows.AppLifecycle;

/// <summary>
/// Registers an unpackaged app to be started for a URL scheme, for file types, or at sign-in.
/// Windows writes the per-user registry keys the shell reads (<c>HKCU\Software\Classes</c> and the <c>Run</c> key).
/// Linux writes XDG desktop entries under the user's data directory with the scheme and MIME handlers recorded in
/// the user's <c>mimeapps.list</c>, and autostart entries under the user's config directory; a file type is
/// resolved to a MIME type through the shared MIME database, and an unknown one is an
/// <see cref="ArgumentException"/>; supported verbs cannot be expressed and are ignored.
/// macOS registers startup activation as a user launch agent (it takes effect at the next login) and throws
/// <see cref="PlatformNotSupportedException"/> for schemes and file types, which an app bundle declares in its
/// <c>Info.plist</c>.
/// An empty <c>exePath</c> is the executable of the current process. Registrations are per user and never need
/// elevation.
/// The registered command line carries a kind marker (<c>----ms-protocol:&lt;uri&gt;</c>, <c>----ms-file</c> followed by
/// the paths, <c>----ms-startup:&lt;taskId&gt;</c>) that <see cref="AppInstance.GetActivatedEventArgs"/> turns back
/// into a <see cref="ExtendedActivationKind.Protocol"/>, <see cref="ExtendedActivationKind.File"/> or
/// <see cref="ExtendedActivationKind.StartupTask"/> activation. Only the protocol marker is the real runtime's form.
/// </summary>
public static class ActivationRegistrationManager
{
	static readonly Regex _scheme = new Regex("^[A-Za-z][A-Za-z0-9+.-]*$", RegexOptions.CultureInvariant);

	static IActivationStore? _store;

	/// <summary>The platform store; tests replace it with one that writes to a directory or key of their own.</summary>
	internal static IActivationStore Store
	{
		get => _store ??= CreateStore();
		set => _store = value;
	}

	public static void RegisterForFileTypeActivation(string[] supportedFileTypes, string logo, string displayName,
		string[] supportedVerbs, string exePath)
	{
		RequireList(supportedFileTypes, nameof(supportedFileTypes));
		Store.RegisterFileTypes(supportedFileTypes, logo ?? string.Empty, DisplayName(displayName, exePath),
			supportedVerbs ?? new string[0], ExePath(exePath));
	}

	public static void RegisterForProtocolActivation(string scheme, string logo, string displayName, string exePath)
	{
		RequireScheme(scheme);
		Store.RegisterProtocol(scheme, logo ?? string.Empty, DisplayName(displayName, exePath), ExePath(exePath));
	}

	public static void RegisterForStartupActivation(string taskId, string exePath)
	{
		if (string.IsNullOrWhiteSpace(taskId))
			throw new ArgumentException("The task id must not be empty.", nameof(taskId));
		Store.RegisterStartup(taskId, ExePath(exePath));
	}

	public static void UnregisterForFileTypeActivation(string[] fileTypes, string exePath)
	{
		RequireList(fileTypes, nameof(fileTypes));
		Store.UnregisterFileTypes(fileTypes, ExePath(exePath));
	}

	public static void UnregisterForProtocolActivation(string scheme, string exePath)
	{
		RequireScheme(scheme);
		Store.UnregisterProtocol(scheme, ExePath(exePath));
	}

	public static void UnregisterForStartupActivation(string taskId)
	{
		if (string.IsNullOrWhiteSpace(taskId))
			throw new ArgumentException("The task id must not be empty.", nameof(taskId));
		Store.UnregisterStartup(taskId);
	}

	static string ExePath(string exePath)
	{
		if (!string.IsNullOrEmpty(exePath))
			return exePath;
		using var process = Process.GetCurrentProcess();
		return process.MainModule?.FileName ?? throw new InvalidOperationException("The executable path is unknown.");
	}

	static string DisplayName(string displayName, string exePath) =>
		string.IsNullOrEmpty(displayName)
			? global::System.IO.Path.GetFileNameWithoutExtension(ExePath(exePath))
			: displayName;

	static void RequireScheme(string scheme)
	{
		if (scheme == null || !_scheme.IsMatch(scheme))
			throw new ArgumentException("The scheme must start with a letter and hold letters, digits, +, - and .",
				nameof(scheme));
	}

	static void RequireList(string[] list, string parameter)
	{
		if (list == null || list.Length == 0)
			throw new ArgumentException("At least one file type is required.", parameter);
		foreach (var item in list)
			if (string.IsNullOrWhiteSpace(item))
				throw new ArgumentException("A file type must not be empty.", parameter);
	}

	static IActivationStore CreateStore()
	{
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			return new RegistryActivationStore();
		if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
			return LaunchAgentActivationStore.ForCurrentUser();
		return XdgActivationStore.ForCurrentUser();
	}
}
