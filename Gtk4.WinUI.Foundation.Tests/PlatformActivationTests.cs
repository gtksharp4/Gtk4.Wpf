using System;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using Microsoft.Win32;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.Security.AccessControl;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>
/// Activation registration written to a temporary directory (Linux, macOS) or to a key of the test's own (Windows),
/// and the app container security descriptors.
/// </summary>
public sealed class PlatformActivationTests : IDisposable
{
	readonly string _root = Directory.CreateTempSubdirectory("activation").FullName;
	readonly string _registryRoot = @"Software\Gtk4WinUITest\" + Guid.NewGuid().ToString("N");

	public void Dispose()
	{
		ActivationRegistrationManager.Store = null!;
		Directory.Delete(_root, true);
		if (OperatingSystem.IsWindows())
			Registry.CurrentUser.DeleteSubKeyTree(_registryRoot, false);
	}

	XdgActivationStore Xdg()
	{
		string globs = Path.Combine(_root, "globs2");
		File.WriteAllText(globs, "# comment\n50:text/plain:*.txt\n10:text/x-low:*.txt\n50:image/png:*.png\n");
		var store = new XdgActivationStore(Path.Combine(_root, "data"), Path.Combine(_root, "config"), new[] { globs });
		ActivationRegistrationManager.Store = store;
		return store;
	}

	string Exe => Path.Combine(_root, "my app", "demo.exe");

	[Fact]
	public void Protocol_activation_writes_a_desktop_entry_and_the_default_handler()
	{
		var store = Xdg();
		ActivationRegistrationManager.RegisterForProtocolActivation("gtk4demo", "icon.png", "Demo", Exe);
		string entry = File.ReadAllText(store.ApplicationsFile("demo-handler-gtk4demo"));
		Assert.Contains("Name=Demo\n", entry);
		Assert.Contains("Exec=\"" + Exe.Replace("\\", "\\\\") + "\" ----ms-protocol:%u\n", entry);
		Assert.Contains("Icon=icon.png\n", entry);
		Assert.Contains("MimeType=x-scheme-handler/gtk4demo;\n", entry);
		Assert.Contains("NoDisplay=true", entry);
		Assert.Contains("x-scheme-handler/gtk4demo=demo-handler-gtk4demo.desktop", File.ReadAllLines(store.MimeAppsList));
		Assert.Contains("[Default Applications]", File.ReadAllLines(store.MimeAppsList));

		ActivationRegistrationManager.UnregisterForProtocolActivation("gtk4demo", Exe);
		Assert.False(File.Exists(store.ApplicationsFile("demo-handler-gtk4demo")));
		Assert.DoesNotContain(File.ReadAllLines(store.MimeAppsList), l => l.StartsWith("x-scheme-handler/gtk4demo"));
	}

	[Fact]
	public void The_default_handler_replaces_the_line_of_the_same_type_and_keeps_the_other_lines()
	{
		var store = Xdg();
		Directory.CreateDirectory(Path.GetDirectoryName(store.MimeAppsList)!);
		File.WriteAllText(store.MimeAppsList,
			"[Added Associations]\nfoo/bar=a.desktop\n\n[Default Applications]\nx-scheme-handler/gtk4demo=other.desktop\n"
			+ "text/html=browser.desktop\n\n[Removed Associations]\nbaz/qux=b.desktop\n");
		ActivationRegistrationManager.RegisterForProtocolActivation("gtk4demo", string.Empty, string.Empty, Exe);
		var lines = File.ReadAllLines(store.MimeAppsList);
		Assert.Single(lines, l => l.StartsWith("x-scheme-handler/gtk4demo="));
		Assert.Contains("x-scheme-handler/gtk4demo=demo-handler-gtk4demo.desktop", lines);
		Assert.Contains("text/html=browser.desktop", lines);
		Assert.Contains("foo/bar=a.desktop", lines);
		Assert.Contains("baz/qux=b.desktop", lines);
		Assert.True(Array.IndexOf(lines, "x-scheme-handler/gtk4demo=demo-handler-gtk4demo.desktop")
			< Array.IndexOf(lines, "[Removed Associations]"));
		Assert.Contains("Name=demo\n", File.ReadAllText(store.ApplicationsFile("demo-handler-gtk4demo")));
	}

	[Fact]
	public void A_default_handler_that_belongs_to_another_app_is_not_removed()
	{
		var store = Xdg();
		Directory.CreateDirectory(Path.GetDirectoryName(store.MimeAppsList)!);
		File.WriteAllText(store.MimeAppsList, "[Default Applications]\nx-scheme-handler/gtk4demo=other.desktop\n");
		ActivationRegistrationManager.UnregisterForProtocolActivation("gtk4demo", Exe);
		Assert.Contains("x-scheme-handler/gtk4demo=other.desktop", File.ReadAllLines(store.MimeAppsList));
	}

	[Fact]
	public void File_type_activation_resolves_extensions_through_the_mime_database()
	{
		var store = Xdg();
		ActivationRegistrationManager.RegisterForFileTypeActivation(new[] { ".txt", "png", "application/x-demo" }, string.Empty,
			"Demo", new[] { "open", "edit" }, Exe);
		Assert.Contains("MimeType=text/plain;\n", File.ReadAllText(store.ApplicationsFile("demo-open-txt")));
		Assert.Contains("%F", File.ReadAllText(store.ApplicationsFile("demo-open-png")));
		Assert.Contains("MimeType=application/x-demo;\n", File.ReadAllText(store.ApplicationsFile("demo-open-application.x-demo")));
		var lines = File.ReadAllLines(store.MimeAppsList);
		Assert.Contains("text/plain=demo-open-txt.desktop", lines);
		Assert.Contains("image/png=demo-open-png.desktop", lines);

		ActivationRegistrationManager.UnregisterForFileTypeActivation(new[] { ".txt", "png" }, Exe);
		Assert.False(File.Exists(store.ApplicationsFile("demo-open-txt")));
		Assert.DoesNotContain(File.ReadAllLines(store.MimeAppsList), l => l.StartsWith("text/plain="));
		Assert.Contains("application/x-demo=demo-open-application.x-demo.desktop", File.ReadAllLines(store.MimeAppsList));
	}

	[Fact]
	public void An_extension_without_a_mime_type_is_rejected_before_anything_is_written()
	{
		var store = Xdg();
		var error = Assert.Throws<ArgumentException>(() => ActivationRegistrationManager.RegisterForFileTypeActivation(
			new[] { ".txt", ".zzzunknown" }, string.Empty, "Demo", new string[0], Exe));
		Assert.Contains(".zzzunknown", error.Message);
		Assert.False(Directory.Exists(Path.Combine(_root, "data", "applications")));
		Assert.False(File.Exists(store.MimeAppsList));
	}

	[Fact]
	public void Startup_activation_writes_an_autostart_entry()
	{
		Xdg();
		ActivationRegistrationManager.RegisterForStartupActivation("Demo.Startup", Exe);
		string file = Path.Combine(_root, "config", "autostart", "Demo.Startup.desktop");
		Assert.Contains("Exec=\"" + Exe.Replace("\\", "\\\\") + "\" \"----ms-startup:Demo.Startup\"\n",
			File.ReadAllText(file));
		ActivationRegistrationManager.UnregisterForStartupActivation("Demo.Startup");
		Assert.False(File.Exists(file));
		ActivationRegistrationManager.UnregisterForStartupActivation("Demo.Startup");
	}

	[Fact]
	public void The_arguments_are_checked()
	{
		Xdg();
		Assert.Throws<ArgumentException>(() => ActivationRegistrationManager.RegisterForProtocolActivation("1bad", "", "", Exe));
		Assert.Throws<ArgumentException>(() => ActivationRegistrationManager.RegisterForProtocolActivation("a b", "", "", Exe));
		Assert.Throws<ArgumentException>(() => ActivationRegistrationManager.RegisterForStartupActivation(" ", Exe));
		Assert.Throws<ArgumentException>(() =>
			ActivationRegistrationManager.RegisterForFileTypeActivation(new string[0], "", "", new string[0], Exe));
	}

	[Fact]
	public void An_empty_executable_path_is_the_current_process()
	{
		var store = Xdg();
		ActivationRegistrationManager.RegisterForProtocolActivation("gtk4demo", string.Empty, string.Empty, string.Empty);
		using var process = System.Diagnostics.Process.GetCurrentProcess();
		string id = ActivationNames.Id(process.MainModule!.FileName);
		Assert.True(File.Exists(store.ApplicationsFile(id + "-handler-gtk4demo")));
	}

	[Fact]
	public void A_launch_agent_starts_the_app_at_login_and_bundle_declarations_are_refused()
	{
		var store = new LaunchAgentActivationStore(Path.Combine(_root, "agents"));
		store.RegisterStartup("com.example.demo", "/Applications/Demo & Co/demo");
		string plist = File.ReadAllText(Path.Combine(_root, "agents", "com.example.demo.plist"));
		Assert.Contains("<string>com.example.demo</string>", plist);
		Assert.Contains("<string>/Applications/Demo &amp; Co/demo</string>", plist);
		Assert.Contains("<string>----ms-startup:com.example.demo</string>", plist);
		Assert.Contains("<key>RunAtLoad</key>\n\t<true/>", plist);
		store.UnregisterStartup("com.example.demo");
		Assert.Empty(Directory.GetFiles(Path.Combine(_root, "agents")));
		Assert.Throws<PlatformNotSupportedException>(() => store.RegisterProtocol("a", "", "", Exe));
		Assert.Throws<PlatformNotSupportedException>(() => store.RegisterFileTypes(new[] { ".a" }, "", "", new string[0], Exe));
	}

	[Fact]
	[SupportedOSPlatform("windows")]
	public void The_registry_store_writes_the_per_user_keys_and_removes_only_its_own()
	{
		Assert.SkipUnless(OperatingSystem.IsWindows(), "The registry store is the Windows one.");
		string classes = _registryRoot + @"\Classes";
		string run = _registryRoot + @"\Run";
		var store = new RegistryActivationStore(classes, run);
		string exe = @"C:\Apps\Demo\demo.exe";
		ActivationRegistrationManager.Store = store;

		ActivationRegistrationManager.RegisterForProtocolActivation("gtk4demo", @"C:\Apps\Demo\demo.ico", "Demo", exe);
		using (var key = Registry.CurrentUser.OpenSubKey(classes + @"\gtk4demo"))
		{
			Assert.Equal("URL:Demo", key!.GetValue(null));
			Assert.Equal(string.Empty, key.GetValue("URL Protocol"));
			Assert.Equal("\"" + exe + "\" ----ms-protocol:%1", key.OpenSubKey(@"shell\open\command")!.GetValue(null));
			Assert.Equal(@"C:\Apps\Demo\demo.ico", key.OpenSubKey("DefaultIcon")!.GetValue(null));
		}
		ActivationRegistrationManager.UnregisterForProtocolActivation("gtk4demo", @"C:\Apps\Other\other.exe");
		Assert.NotNull(Registry.CurrentUser.OpenSubKey(classes + @"\gtk4demo"));
		ActivationRegistrationManager.UnregisterForProtocolActivation("gtk4demo", exe);
		Assert.Null(Registry.CurrentUser.OpenSubKey(classes + @"\gtk4demo"));

		ActivationRegistrationManager.RegisterForFileTypeActivation(new[] { ".gtk4x", "gtk4y" }, string.Empty, "Demo files",
			new[] { "open", "print" }, exe);
		using (var key = Registry.CurrentUser.OpenSubKey(classes + @"\demo.gtk4x"))
		{
			Assert.Equal("Demo files", key!.GetValue(null));
			Assert.NotNull(key.OpenSubKey(@"shell\open\command"));
			Assert.Equal("\"" + exe + "\" ----ms-file \"%1\"", key.OpenSubKey(@"shell\print\command")!.GetValue(null));
		}
		using (var progIds = Registry.CurrentUser.OpenSubKey(classes + @"\.gtk4y\OpenWithProgids"))
			Assert.Contains("demo.gtk4y", progIds!.GetValueNames());
		ActivationRegistrationManager.UnregisterForFileTypeActivation(new[] { ".gtk4x", "gtk4y" }, exe);
		Assert.Null(Registry.CurrentUser.OpenSubKey(classes + @"\demo.gtk4x"));
		using (var progIds = Registry.CurrentUser.OpenSubKey(classes + @"\.gtk4y\OpenWithProgids"))
			Assert.DoesNotContain("demo.gtk4y", progIds!.GetValueNames());

		ActivationRegistrationManager.RegisterForStartupActivation("DemoStartup", exe);
		using (var key = Registry.CurrentUser.OpenSubKey(run))
			Assert.Equal("\"" + exe + "\" \"----ms-startup:DemoStartup\"", key!.GetValue("DemoStartup"));
		ActivationRegistrationManager.UnregisterForStartupActivation("DemoStartup");
		using (var key = Registry.CurrentUser.OpenSubKey(run))
			Assert.Null(key!.GetValue("DemoStartup"));
	}

	[Fact]
	[SupportedOSPlatform("windows")]
	public void The_app_container_descriptor_grants_each_container_and_the_principal()
	{
		Assert.SkipUnless(OperatingSystem.IsWindows(), "App containers exist on Windows only.");
		var requests = new[]
		{
			new AppContainerNameAndAccess("microsoft.windows.cortana_cw5n1h2txyewy", 0x1F0003),
			new AppContainerNameAndAccess("Microsoft.WindowsCalculator_8wekyb3d8bbwe", 0x100000),
		};
		string sddl = SecurityDescriptorHelpers.GetSddlForAppContainerNames(requests, "S-1-5-18", 0x1F01FF);
		var aces = sddl.Substring(2).Split(new[] { '(' }, StringSplitOptions.RemoveEmptyEntries);
		Assert.StartsWith("D:", sddl);
		Assert.Equal(3, aces.Length);
		Assert.StartsWith("A;;0x1f0003;;;S-1-15-2-", aces[0]);
		Assert.StartsWith("A;;0x100000;;;S-1-15-2-", aces[1]);
		Assert.NotEqual(aces[0].Split(';')[5], aces[1].Split(';')[5]);
		Assert.Equal("A;;0x1f01ff;;;S-1-5-18)", aces[2]);
		Assert.Equal(sddl, SecurityDescriptorHelpers.GetSddlForAppContainerNames(requests, "S-1-5-18", 0x1F01FF));
		Assert.DoesNotContain("S-1-5-18", SecurityDescriptorHelpers.GetSddlForAppContainerNames(requests, null!, 0));

		var bytes = SecurityDescriptorHelpers.GetSecurityDescriptorBytesFromAppContainerNames(requests, "S-1-5-18", 0x1F01FF);
		var descriptor = new System.Security.AccessControl.RawSecurityDescriptor(bytes, 0);
		Assert.Equal(3, descriptor.DiscretionaryAcl!.Count);
		Assert.Throws<ArgumentException>(() => SecurityDescriptorHelpers.GetSddlForAppContainerNames(
			new[] { new AppContainerNameAndAccess(string.Empty, 1) }, null!, 0));
	}

	[Fact]
	public void The_security_helpers_refuse_other_platforms()
	{
		Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has app containers.");
		Assert.Throws<PlatformNotSupportedException>(() => SecurityDescriptorHelpers.GetSddlForAppContainerNames(
			new AppContainerNameAndAccess[0], null!, 0));
		Assert.Throws<ArgumentNullException>(() => SecurityDescriptorHelpers.GetSddlForAppContainerNames(null!, null!, 0));
	}
}
