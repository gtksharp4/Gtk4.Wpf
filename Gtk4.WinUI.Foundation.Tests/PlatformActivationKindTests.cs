using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Windows.AppLifecycle;
using Windows.ApplicationModel.Activation;
using Windows.Storage;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>The command lines that the activation registration writes, read back as the activation they stand for.</summary>
public sealed class PlatformActivationKindTests : IDisposable
{
	readonly string _root = Directory.CreateTempSubdirectory("activationkind").FullName;

	public void Dispose()
	{
		ActivationRegistrationManager.Store = null!;
		Directory.Delete(_root, true);
	}

	string Exe => Path.Combine(_root, "demo");

	static string Quote(string argument) => argument;

	// The arguments after the quoted program of a registered command line, split the way the C runtime does.
	static List<string> ArgumentsAfterProgram(string command)
	{
		int end = command.IndexOf('"', 1);
		var rest = command.Substring(end + 1).Trim();
		var result = new List<string>();
		var current = new System.Text.StringBuilder();
		bool quoted = false, any = false;
		foreach (char c in rest)
		{
			if (c == '"')
			{
				quoted = !quoted;
				any = true;
			}
			else if (c == ' ' && !quoted)
			{
				if (any || current.Length > 0)
					result.Add(current.ToString());
				current.Clear();
				any = false;
			}
			else
				current.Append(c);
		}
		if (any || current.Length > 0)
			result.Add(current.ToString());
		return result;
	}

	static string ExecLine(string desktopFile) =>
		File.ReadAllLines(desktopFile).Single(l => l.StartsWith("Exec=", StringComparison.Ordinal)).Substring(5);

	XdgActivationStore Xdg()
	{
		var store = new XdgActivationStore(Path.Combine(_root, "data"), Path.Combine(_root, "config"), new string[0]);
		ActivationRegistrationManager.Store = store;
		return store;
	}

	[Fact]
	public void A_registered_protocol_command_line_is_a_protocol_activation()
	{
		var store = Xdg();
		ActivationRegistrationManager.RegisterForProtocolActivation("gtk4demo", "", "Demo", Exe);
		var args = ArgumentsAfterProgram(ExecLine(store.ApplicationsFile("demo-handler-gtk4demo")).Replace("%u",
			"gtk4demo://open/item?id=7"));

		var activation = ActivationMarkers.Parse(args, Quote);

		Assert.Equal(ExtendedActivationKind.Protocol, activation.Kind);
		var protocol = Assert.IsAssignableFrom<IProtocolActivatedEventArgs>(activation.Data);
		Assert.Equal(ActivationKind.Protocol, protocol.Kind);
		Assert.Equal("gtk4demo://open/item?id=7", protocol.Uri.OriginalString);
	}

	[Fact]
	public void The_windows_protocol_command_is_a_protocol_activation()
	{
		string command = RegistryActivationStore.ProtocolCommand(@"C:\Apps\Demo\demo.exe")
			.Replace("%1", "gtk4demo://run");
		var activation = ActivationMarkers.Parse(ArgumentsAfterProgram(command), Quote);
		Assert.Equal(ExtendedActivationKind.Protocol, activation.Kind);
		Assert.Equal("gtk4demo://run", ((IProtocolActivatedEventArgs)activation.Data).Uri.OriginalString);
	}

	[Fact]
	public void A_registered_file_command_line_is_a_file_activation_with_every_path()
	{
		string first = Path.Combine(_root, "my files", "a.txt");
		string second = Path.Combine(_root, "b.txt");

		string xdg = ExecLineOfFileRegistration().Replace("%F", "\"" + first + "\" \"" + second + "\"");
		string windows = RegistryActivationStore.FileCommand(@"C:\Apps\Demo\demo.exe").Replace("%1", first);

		foreach (var (command, paths) in new[] { (xdg, new[] { first, second }), (windows, new[] { first }) })
		{
			var activation = ActivationMarkers.Parse(ArgumentsAfterProgram(command), Quote);
			Assert.Equal(ExtendedActivationKind.File, activation.Kind);
			var file = Assert.IsAssignableFrom<IFileActivatedEventArgs>(activation.Data);
			Assert.Equal(ActivationKind.File, file.Kind);
			Assert.Equal(paths, file.Files.Select(f => ((IStorageItem)f).Path));
		}
	}

	string ExecLineOfFileRegistration()
	{
		var store = Xdg();
		ActivationRegistrationManager.RegisterForFileTypeActivation(new[] { "text/x-demo" }, "", "Demo", new string[0], Exe);
		return ExecLine(store.ApplicationsFile("demo-open-text.x-demo"));
	}

	[Fact]
	public void A_registered_startup_command_line_is_a_startup_task_activation()
	{
		Xdg();
		ActivationRegistrationManager.RegisterForStartupActivation("Demo.Startup", Exe);
		string autostart = Path.Combine(_root, "config", "autostart", "Demo.Startup.desktop");

		foreach (var command in new[] { ExecLine(autostart), "\"/a/demo\" \"----ms-startup:Demo.Startup\"" })
		{
			var activation = ActivationMarkers.Parse(ArgumentsAfterProgram(command), Quote);
			Assert.Equal(ExtendedActivationKind.StartupTask, activation.Kind);
			var startup = Assert.IsAssignableFrom<IStartupTaskActivatedEventArgs>(activation.Data);
			Assert.Equal(ActivationKind.StartupTask, startup.Kind);
			Assert.Equal("Demo.Startup", startup.TaskId);
		}
	}

	[Theory]
	[InlineData("")]
	[InlineData("--verbose file.txt")]
	[InlineData("----ms-protocol:not a uri")]
	[InlineData("----ms-file")]
	[InlineData("----ms-startup:")]
	public void Any_other_command_line_is_a_launch_with_the_arguments(string line)
	{
		var args = line.Length == 0 ? new List<string>() : line.Split(' ').ToList();
		var activation = ActivationMarkers.Parse(args, Quote);
		Assert.Equal(ExtendedActivationKind.Launch, activation.Kind);
		Assert.Equal(string.Join(" ", args), ((ILaunchActivatedEventArgs)activation.Data).Arguments);
	}
}
