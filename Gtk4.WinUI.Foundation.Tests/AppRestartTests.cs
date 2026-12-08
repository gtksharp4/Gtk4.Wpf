using System;
using System.Collections.Generic;
using Microsoft.Windows.AppLifecycle;
using Windows.ApplicationModel.Core;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>
/// <see cref="AppInstance.Restart"/> over a fake launcher and terminator: the test process is never restarted.
/// </summary>
public sealed class AppRestartTests : IDisposable
{
	readonly Func<string, string, bool> _launch = AppRestart.Launch;
	readonly Action<int> _terminate = AppRestart.Terminate;
	readonly string _key = "restart-" + Guid.NewGuid().ToString("N");

	public void Dispose()
	{
		AppRestart.Launch = _launch;
		AppRestart.Terminate = _terminate;
		AppInstance.GetCurrent().UnregisterKey();
	}

	[Fact]
	public void A_program_started_directly_restarts_with_the_arguments_as_its_command_line()
	{
		var command = AppRestart.Command("/apps/Sample", "/apps/Sample.dll", "--open a.txt");
		Assert.Equal(("/apps/Sample", "--open a.txt"), command);
		Assert.Equal(("/apps/Sample", string.Empty), AppRestart.Command("/apps/Sample", null, null));
	}

	[Fact]
	public void A_program_under_the_dotnet_host_restarts_through_the_host_with_its_assembly()
	{
		Assert.Equal(("/dotnet/dotnet", "\"/apps/Sample.dll\" x"), AppRestart.Command("/dotnet/dotnet", "/apps/Sample.dll", "x"));
		Assert.Equal(("/d/dotnet.exe", "\"/a/S.dll\""),
			AppRestart.Command("/d/dotnet.exe", "/a/S.dll", ""));
		Assert.Null(AppRestart.Command("/dotnet/dotnet", null, "x"));
		Assert.Null(AppRestart.Command(null, "/apps/Sample.dll", "x"));
	}

	[Fact]
	public void Restart_launches_the_program_then_ends_the_process_and_releases_the_instance_key_first()
	{
		var instance = AppInstance.FindOrRegisterForKey(_key);
		Assert.True(instance.IsKeyHeld);
		var calls = new List<string>();
		AppRestart.Launch = (file, arguments) =>
		{
			calls.Add("launch");
			// The key is free when the new process starts, so it becomes the owner.
			calls.Add(instance.IsKeyHeld ? "key held" : "key free");
			return true;
		};
		AppRestart.Terminate = code => calls.Add("exit " + code);
		Assert.Equal(AppRestartFailureReason.Other, AppInstance.Restart("--again"));
		Assert.Equal(new[] { "launch", "key free", "exit 0" }, calls);
	}

	[Fact]
	public void A_program_that_cannot_be_started_is_not_restarted_and_keeps_the_instance_key()
	{
		var instance = AppInstance.FindOrRegisterForKey(_key);
		bool exited = false;
		AppRestart.Launch = (file, arguments) => false;
		AppRestart.Terminate = code => exited = true;
		Assert.Equal(AppRestartFailureReason.Other, AppInstance.Restart("x"));
		Assert.False(exited);
		Assert.True(instance.IsKeyHeld);
		Assert.Equal(_key, instance.Key);
	}
}
