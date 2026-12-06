using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Microsoft.Windows.AppLifecycle;

/// <summary>Where the activation registrations of one platform are kept.</summary>
interface IActivationStore
{
	void RegisterProtocol(string scheme, string logo, string displayName, string exePath);

	void UnregisterProtocol(string scheme, string exePath);

	void RegisterFileTypes(string[] fileTypes, string logo, string displayName, string[] verbs, string exePath);

	void UnregisterFileTypes(string[] fileTypes, string exePath);

	void RegisterStartup(string taskId, string exePath);

	void UnregisterStartup(string taskId);
}

static class ActivationNames
{
	/// <summary>A name made of letters, digits and dots, for ids derived from an executable or an extension.</summary>
	public static string Safe(string text)
	{
		var builder = new StringBuilder();
		foreach (char c in text)
			builder.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '.');
		return builder.ToString().Trim('.');
	}

	public static string Id(string exePath) => Safe(Path.GetFileNameWithoutExtension(exePath));

	public static void Delete(string file)
	{
		if (File.Exists(file))
			File.Delete(file);
	}

	public static string Extension(string fileType) =>
		fileType.StartsWith(".", StringComparison.Ordinal) ? fileType : "." + fileType;
}

/// <summary>
/// Linux: XDG desktop entries under the user's data directory, the scheme and MIME handlers recorded as defaults in
/// the user's <c>mimeapps.list</c>, and autostart entries under the user's config directory. File types are
/// resolved to MIME types through the shared MIME database (<c>globs2</c>); a MIME type written as
/// <c>type/subtype</c> is taken as it is. A desktop entry cannot carry verbs, so the supported verbs are not
/// recorded: every registration opens the file.
/// </summary>
sealed class XdgActivationStore : IActivationStore
{
	readonly string _dataHome;
	readonly string _configHome;
	readonly IReadOnlyList<string> _globsFiles;

	public XdgActivationStore(string dataHome, string configHome, IReadOnlyList<string> globsFiles)
	{
		_dataHome = dataHome;
		_configHome = configHome;
		_globsFiles = globsFiles;
	}

	public static XdgActivationStore ForCurrentUser()
	{
		string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		string dataHome = NonEmpty("XDG_DATA_HOME") ?? Path.Combine(home, ".local", "share");
		string configHome = NonEmpty("XDG_CONFIG_HOME") ?? Path.Combine(home, ".config");
		var dataDirs = (NonEmpty("XDG_DATA_DIRS") ?? "/usr/local/share:/usr/share").Split(':');
		var globs = new[] { dataHome }.Concat(dataDirs).Select(d => Path.Combine(d, "mime", "globs2")).ToList();
		return new XdgActivationStore(dataHome, configHome, globs);
	}

	public void RegisterProtocol(string scheme, string logo, string displayName, string exePath)
	{
		string file = ApplicationsFile(ActivationNames.Id(exePath) + "-handler-" + scheme);
		WriteDesktop(file, displayName, exePath, ActivationMarkers.ProtocolArgument("%u"), logo,
			"x-scheme-handler/" + scheme, hidden: true);
		SetDefault("x-scheme-handler/" + scheme, Path.GetFileName(file));
	}

	public void UnregisterProtocol(string scheme, string exePath)
	{
		string file = ApplicationsFile(ActivationNames.Id(exePath) + "-handler-" + scheme);
		Delete(file);
		ClearDefault("x-scheme-handler/" + scheme, Path.GetFileName(file));
	}

	public void RegisterFileTypes(string[] fileTypes, string logo, string displayName, string[] verbs, string exePath)
	{
		var resolved = fileTypes.Select(t => (type: t, mime: MimeType(t))).ToList();
		var unknown = resolved.Where(r => r.mime == null).Select(r => r.type).ToList();
		if (unknown.Count > 0)
			throw new ArgumentException("No MIME type is known for " + string.Join(", ", unknown)
				+ "; pass a MIME type (type/subtype) or install the shared MIME database.", nameof(fileTypes));
		foreach (var (type, mime) in resolved)
		{
			string file = ApplicationsFile(ActivationNames.Id(exePath) + "-open-" + ActivationNames.Safe(type));
			WriteDesktop(file, displayName, exePath, ActivationMarkers.File + " %F", logo, mime!, hidden: false);
			SetDefault(mime!, Path.GetFileName(file));
		}
	}

	public void UnregisterFileTypes(string[] fileTypes, string exePath)
	{
		foreach (var type in fileTypes)
		{
			string file = ApplicationsFile(ActivationNames.Id(exePath) + "-open-" + ActivationNames.Safe(type));
			Delete(file);
			string? mime = MimeType(type);
			if (mime != null)
				ClearDefault(mime, Path.GetFileName(file));
		}
	}

	public void RegisterStartup(string taskId, string exePath)
	{
		string file = Path.Combine(_configHome, "autostart", ActivationNames.Safe(taskId) + ".desktop");
		WriteDesktop(file, taskId, exePath, ExecQuote(ActivationMarkers.StartupArgument(taskId)), string.Empty,
			string.Empty, hidden: false);
	}

	public void UnregisterStartup(string taskId) =>
		Delete(Path.Combine(_configHome, "autostart", ActivationNames.Safe(taskId) + ".desktop"));

	static void Delete(string file) => ActivationNames.Delete(file);

	internal string ApplicationsFile(string name) => Path.Combine(_dataHome, "applications", name + ".desktop");

	internal string MimeAppsList => Path.Combine(_configHome, "mimeapps.list");

	string? MimeType(string fileType)
	{
		if (fileType.IndexOf('/') > 0)
			return fileType;
		string pattern = "*" + ActivationNames.Extension(fileType);
		string? best = null;
		int bestWeight = -1;
		foreach (var globs in _globsFiles.Where(File.Exists))
		{
			foreach (var line in File.ReadLines(globs))
			{
				var parts = line.Split(':');
				if (parts.Length >= 3 && !line.StartsWith("#", StringComparison.Ordinal)
					&& string.Equals(parts[2], pattern, StringComparison.OrdinalIgnoreCase)
					&& int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int weight)
					&& weight > bestWeight)
				{
					best = parts[1];
					bestWeight = weight;
				}
			}
		}
		return best;
	}

	static void WriteDesktop(string file, string name, string exePath, string argument, string icon, string mimeType,
		bool hidden)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(file)!);
		var text = new StringBuilder();
		text.Append("[Desktop Entry]\nType=Application\nVersion=1.0\nTerminal=false\n");
		text.Append("Name=").Append(Escape(name)).Append('\n');
		text.Append("Exec=").Append(ExecQuote(exePath)).Append(argument.Length > 0 ? " " + argument : string.Empty)
			.Append('\n');
		if (icon.Length > 0)
			text.Append("Icon=").Append(Escape(icon)).Append('\n');
		if (hidden)
			text.Append("NoDisplay=true\n");
		if (mimeType.Length > 0)
			text.Append("MimeType=").Append(mimeType).Append(";\n");
		File.WriteAllText(file, text.ToString(), new UTF8Encoding(false));
	}

	static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\n", "\\n");

	static string ExecQuote(string exePath) =>
		"\"" + exePath.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("`", "\\`").Replace("$", "\\$")
			.Replace("%", "%%") + "\"";

	static string? NonEmpty(string variable)
	{
		string? value = Environment.GetEnvironmentVariable(variable);
		return string.IsNullOrEmpty(value) ? null : value;
	}

	void SetDefault(string mime, string desktopFile)
	{
		var lines = ReadLines();
		int section = lines.FindIndex(l => l.Trim() == "[Default Applications]");
		string entry = mime + "=" + desktopFile;
		if (section < 0)
		{
			if (lines.Count > 0 && lines[lines.Count - 1].Length > 0)
				lines.Add(string.Empty);
			lines.Add("[Default Applications]");
			lines.Add(entry);
		}
		else
		{
			int end = EndOfSection(lines, section);
			int existing = lines.FindIndex(section + 1, end - section - 1, l => l.StartsWith(mime + "=", StringComparison.Ordinal));
			if (existing >= 0)
				lines[existing] = entry;
			else
				lines.Insert(end, entry);
		}
		Directory.CreateDirectory(_configHome);
		File.WriteAllLines(MimeAppsList, lines, new UTF8Encoding(false));
	}

	void ClearDefault(string mime, string desktopFile)
	{
		if (!File.Exists(MimeAppsList))
			return;
		var lines = ReadLines();
		int section = lines.FindIndex(l => l.Trim() == "[Default Applications]");
		if (section < 0)
			return;
		int end = EndOfSection(lines, section);
		int existing = lines.FindIndex(section + 1, end - section - 1, l => l == mime + "=" + desktopFile);
		if (existing < 0)
			return;
		lines.RemoveAt(existing);
		File.WriteAllLines(MimeAppsList, lines, new UTF8Encoding(false));
	}

	List<string> ReadLines() => File.Exists(MimeAppsList) ? File.ReadAllLines(MimeAppsList).ToList() : new List<string>();

	static int EndOfSection(List<string> lines, int section)
	{
		int next = lines.FindIndex(section + 1, l => l.TrimStart().StartsWith("[", StringComparison.Ordinal));
		int end = next < 0 ? lines.Count : next;
		while (end > section + 1 && lines[end - 1].Trim().Length == 0)
			end--;
		return end;
	}
}

/// <summary>
/// Windows: per-user registry keys under <c>HKCU\Software\Classes</c> (protocol keys, extension
/// <c>OpenWithProgids</c> and ProgIDs with their <c>shell\verb\command</c>) and <c>HKCU\...\Run</c> for startup.
/// The roots are parameters so that a test works in a key of its own.
/// </summary>
sealed class RegistryActivationStore : IActivationStore
{
	static readonly UIntPtr CurrentUser = new UIntPtr(0x80000001u);

	readonly string _classes;
	readonly string _run;

	public RegistryActivationStore(string classesRoot = @"Software\Classes",
		string runRoot = @"Software\Microsoft\Windows\CurrentVersion\Run")
	{
		_classes = classesRoot;
		_run = runRoot;
	}

	public void RegisterProtocol(string scheme, string logo, string displayName, string exePath)
	{
		string key = _classes + "\\" + scheme;
		Set(key, null, "URL:" + displayName);
		Set(key, "URL Protocol", string.Empty);
		if (logo.Length > 0)
			Set(key + @"\DefaultIcon", null, logo);
		Set(key + @"\shell\open\command", null, ProtocolCommand(exePath));
	}

	public void UnregisterProtocol(string scheme, string exePath)
	{
		string key = _classes + "\\" + scheme;
		if (string.Equals(Get(key + @"\shell\open\command"), ProtocolCommand(exePath), StringComparison.OrdinalIgnoreCase))
			DeleteTree(key);
	}

	public void RegisterFileTypes(string[] fileTypes, string logo, string displayName, string[] verbs, string exePath)
	{
		foreach (var type in fileTypes)
		{
			string extension = ActivationNames.Extension(type);
			string progId = ProgId(exePath, extension);
			string key = _classes + "\\" + progId;
			Set(key, null, displayName);
			if (logo.Length > 0)
				Set(key + @"\DefaultIcon", null, logo);
			foreach (var verb in verbs.Length > 0 ? verbs : new[] { "open" })
				Set(key + @"\shell\" + verb + @"\command", null, FileCommand(exePath));
			Set(_classes + "\\" + extension + @"\OpenWithProgids", progId, string.Empty);
		}
	}

	public void UnregisterFileTypes(string[] fileTypes, string exePath)
	{
		foreach (var type in fileTypes)
		{
			string extension = ActivationNames.Extension(type);
			string progId = ProgId(exePath, extension);
			DeleteValue(_classes + "\\" + extension + @"\OpenWithProgids", progId);
			DeleteTree(_classes + "\\" + progId);
		}
	}

	public void RegisterStartup(string taskId, string exePath) =>
		Set(_run, taskId, "\"" + exePath + "\" \"" + ActivationMarkers.StartupArgument(taskId) + "\"");

	public void UnregisterStartup(string taskId) => DeleteValue(_run, taskId);

	internal static string ProtocolCommand(string exePath) =>
		"\"" + exePath + "\" " + ActivationMarkers.ProtocolArgument("%1");

	internal static string FileCommand(string exePath) =>
		"\"" + exePath + "\" " + ActivationMarkers.File + " \"%1\"";

	static string ProgId(string exePath, string extension) =>
		ActivationNames.Id(exePath) + "." + ActivationNames.Safe(extension);

	static void Set(string key, string? name, string value)
	{
		int error = RegSetKeyValueW(CurrentUser, key, name, 1, value, (uint)((value.Length + 1) * 2));
		if (error != 0)
			throw new Win32Exception(error);
	}

	static void DeleteTree(string key)
	{
		int error = RegDeleteTreeW(CurrentUser, key);
		if (error != 0 && error != 2)
			throw new Win32Exception(error);
	}

	static void DeleteValue(string key, string name)
	{
		int error = RegDeleteKeyValueW(CurrentUser, key, name);
		if (error != 0 && error != 2)
			throw new Win32Exception(error);
	}

	static string? Get(string key)
	{
		uint size = 0;
		if (RegGetValueW(CurrentUser, key, null, 2, out _, null, ref size) != 0 || size == 0)
			return null;
		var buffer = new StringBuilder((int)(size / 2) + 1);
		if (RegGetValueW(CurrentUser, key, null, 2, out _, buffer, ref size) != 0)
			return null;
		return buffer.ToString();
	}

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
	static extern int RegSetKeyValueW(UIntPtr hKey, string subKey, string? valueName, uint type, string data, uint size);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
	static extern int RegDeleteTreeW(UIntPtr hKey, string subKey);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
	static extern int RegDeleteKeyValueW(UIntPtr hKey, string subKey, string valueName);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
	static extern int RegGetValueW(UIntPtr hKey, string subKey, string? valueName, uint flags, out uint type,
		StringBuilder? data, ref uint size);
}

/// <summary>
/// macOS: only startup activation can be registered at run time, as a user launch agent
/// (<c>~/Library/LaunchAgents/&lt;taskId&gt;.plist</c> with <c>RunAtLoad</c>; it starts at the next login).
/// URL schemes and document types are declared in an app bundle's <c>Info.plist</c> before the app is signed and
/// installed, so registering them from a running process throws <see cref="PlatformNotSupportedException"/>.
/// </summary>
sealed class LaunchAgentActivationStore : IActivationStore
{
	readonly string _agents;

	public LaunchAgentActivationStore(string agentsDirectory)
	{
		_agents = agentsDirectory;
	}

	public static LaunchAgentActivationStore ForCurrentUser() => new LaunchAgentActivationStore(
		Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents"));

	public void RegisterProtocol(string scheme, string logo, string displayName, string exePath) => throw Bundle();

	public void UnregisterProtocol(string scheme, string exePath) => throw Bundle();

	public void RegisterFileTypes(string[] fileTypes, string logo, string displayName, string[] verbs, string exePath) =>
		throw Bundle();

	public void UnregisterFileTypes(string[] fileTypes, string exePath) => throw Bundle();

	public void RegisterStartup(string taskId, string exePath)
	{
		Directory.CreateDirectory(_agents);
		string plist = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n"
			+ "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n"
			+ "<plist version=\"1.0\">\n<dict>\n"
			+ "\t<key>Label</key>\n\t<string>" + Xml(taskId) + "</string>\n"
			+ "\t<key>ProgramArguments</key>\n\t<array>\n\t\t<string>" + Xml(exePath) + "</string>\n"
			+ "\t\t<string>" + Xml(ActivationMarkers.StartupArgument(taskId)) + "</string>\n\t</array>\n"
			+ "\t<key>RunAtLoad</key>\n\t<true/>\n</dict>\n</plist>\n";
		File.WriteAllText(AgentFile(taskId), plist, new UTF8Encoding(false));
	}

	public void UnregisterStartup(string taskId) => ActivationNames.Delete(AgentFile(taskId));

	string AgentFile(string taskId) => Path.Combine(_agents, ActivationNames.Safe(taskId) + ".plist");

	static string Xml(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

	static PlatformNotSupportedException Bundle() => new PlatformNotSupportedException(
		"On macOS URL schemes and document types are declared in the Info.plist of the app bundle, not registered at run time.");
}
