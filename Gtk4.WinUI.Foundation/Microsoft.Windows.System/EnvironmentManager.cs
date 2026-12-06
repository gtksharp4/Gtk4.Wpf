using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;

namespace Microsoft.Windows.System;

/// <summary>
/// Reads and changes environment variables of the process, the user or the machine.
/// The process scope works on every platform. The user and machine scopes are the persistent per-user and
/// per-machine variables of Windows (the registry, through <see cref="Environment"/>); on other platforms there
/// is no such store, <see cref="IsSupported"/> is false and every operation of those two scopes throws
/// <see cref="PlatformNotSupportedException"/>. Changing the machine scope needs administrator rights and fails
/// with the operating system's <see cref="global::System.Security.SecurityException"/> otherwise.
/// <see cref="AreChangesTracked"/> is always false: change tracking belongs to packaged apps (the package manager
/// reverts the changes when the app is uninstalled), and there is no package here.
/// A variable that does not exist reads as the empty string, and setting a variable to the empty string removes it.
/// <see cref="AppendToPath"/> and <see cref="AddExecutableFileExtension"/> do nothing when the entry is already in
/// the list; the lists use <see cref="Path.PathSeparator"/> (a semicolon on Windows).
/// </summary>
public sealed class EnvironmentManager
{
	const string PathName = "PATH";
	const string PathExtName = "PATHEXT";

	readonly EnvironmentVariableTarget _target;

	internal EnvironmentManager(EnvironmentVariableTarget target, IEnvironmentStore? store = null)
	{
		_target = target;
		Store = store ?? new SystemEnvironmentStore(target);
	}

	internal IEnvironmentStore Store { get; }

	/// <summary>True on Windows, the only platform with persistent user and machine environment variables.</summary>
	public static bool IsSupported => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

	public bool AreChangesTracked => false;

	public static EnvironmentManager GetForProcess() => new EnvironmentManager(EnvironmentVariableTarget.Process);

	public static EnvironmentManager GetForUser() => new EnvironmentManager(EnvironmentVariableTarget.User);

	public static EnvironmentManager GetForMachine() => new EnvironmentManager(EnvironmentVariableTarget.Machine);

	public IReadOnlyDictionary<string, string> GetEnvironmentVariables() => Store.GetAll();

	public string GetEnvironmentVariable(string name)
	{
		RequireName(name);
		return Store.Get(name) ?? string.Empty;
	}

	public void SetEnvironmentVariable(string name, string value)
	{
		RequireName(name);
		Store.Set(name, string.IsNullOrEmpty(value) ? null : value);
	}

	public void AppendToPath(string path) => Append(PathName, path, nameof(path));

	public void RemoveFromPath(string path) => Remove(PathName, path, nameof(path));

	public void AddExecutableFileExtension(string pathExt) => Append(PathExtName, pathExt, nameof(pathExt));

	public void RemoveExecutableFileExtension(string pathExt) => Remove(PathExtName, pathExt, nameof(pathExt));

	void Append(string variable, string entry, string parameter)
	{
		RequireEntry(entry, parameter);
		var entries = Entries(variable);
		if (entries.Any(e => SameEntry(e, entry)))
			return;
		entries.Add(entry);
		Store.Set(variable, string.Join(Path.PathSeparator.ToString(), entries));
	}

	void Remove(string variable, string entry, string parameter)
	{
		RequireEntry(entry, parameter);
		var entries = Entries(variable);
		if (entries.RemoveAll(e => SameEntry(e, entry)) == 0)
			return;
		Store.Set(variable, entries.Count == 0 ? null : string.Join(Path.PathSeparator.ToString(), entries));
	}

	List<string> Entries(string variable) =>
		(Store.Get(variable) ?? string.Empty).Split(new[] { Path.PathSeparator }, StringSplitOptions.RemoveEmptyEntries)
			.ToList();

	static bool SameEntry(string left, string right) =>
		string.Equals(left, right, IsSupported ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

	static void RequireName(string name)
	{
		if (string.IsNullOrEmpty(name))
			throw new ArgumentException("The variable name must not be empty.", nameof(name));
		if (name.IndexOf('=') >= 0)
			throw new ArgumentException("The variable name must not contain '='.", nameof(name));
	}

	static void RequireEntry(string entry, string parameter)
	{
		if (string.IsNullOrWhiteSpace(entry))
			throw new ArgumentException("The entry must not be empty.", parameter);
		if (entry.IndexOf(Path.PathSeparator) >= 0)
			throw new ArgumentException("The entry must be a single list item.", parameter);
	}
}

/// <summary>Where the variables of one scope live.</summary>
interface IEnvironmentStore
{
	IReadOnlyDictionary<string, string> GetAll();

	string? Get(string name);

	void Set(string name, string? value);
}

sealed class SystemEnvironmentStore : IEnvironmentStore
{
	readonly EnvironmentVariableTarget _target;

	public SystemEnvironmentStore(EnvironmentVariableTarget target)
	{
		_target = target;
	}

	public IReadOnlyDictionary<string, string> GetAll()
	{
		Require();
		var comparer = EnvironmentManager.IsSupported ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
		var result = new Dictionary<string, string>(comparer);
		foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables(_target))
			result[(string)entry.Key] = (string?)entry.Value ?? string.Empty;
		return result;
	}

	public string? Get(string name)
	{
		Require();
		return Environment.GetEnvironmentVariable(name, _target);
	}

	public void Set(string name, string? value)
	{
		Require();
		Environment.SetEnvironmentVariable(name, value, _target);
	}

	void Require()
	{
		if (_target != EnvironmentVariableTarget.Process && !EnvironmentManager.IsSupported)
			throw new PlatformNotSupportedException(
				"The user and machine environment variables exist on Windows only.");
	}
}
