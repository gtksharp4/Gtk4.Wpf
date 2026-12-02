using System;
using System.IO;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

[Collection("Environment")]
public class SmokeTests : GtkTestBase
{
	[Fact]
	public void Describe_lists_the_title_the_names_in_tree_order_and_the_texts()
	{
		Run(() =>
		{
			var window = new HelloWindow();
			try
			{
				Assert.Equal(
					"GTK4-WINUI-SMOKE title=\"HelloWinUI\" names=AppTitleBar,RootFrame,Greeting,ClickButton "
					+ "texts=Hello, WinUI on GTK!",
					SmokeProbe.Describe(window));
			}
			finally { window.Peer.Close(); }
		});
	}

	[Fact]
	public void The_smoke_environment_prints_one_line_saves_a_snapshot_and_exits()
	{
		string snapshot = Path.Combine(Path.GetTempPath(), "gtk4-winui-smoke-" + Guid.NewGuid().ToString("N") + ".png");
		var oldOut = Console.Out;
		var captured = new StringWriter();
		Environment.SetEnvironmentVariable("GTK4_WINUI_SMOKE", "1");
		Environment.SetEnvironmentVariable("GTK4_WINUI_SMOKE_SNAPSHOT", snapshot);
		try
		{
			Run(() =>
			{
				Console.SetOut(captured);
				Application.Start(p => new HelloApplication());
			});
		}
		finally
		{
			Console.SetOut(oldOut);
			Environment.SetEnvironmentVariable("GTK4_WINUI_SMOKE", null);
			Environment.SetEnvironmentVariable("GTK4_WINUI_SMOKE_SNAPSHOT", null);
		}
		try
		{
			var lines = captured.ToString().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			Assert.Single(lines);
			Assert.Equal(
				"GTK4-WINUI-SMOKE title=\"HelloWinUI\" names=AppTitleBar,RootFrame,Greeting,ClickButton "
				+ "texts=Hello, WinUI on GTK!",
				lines[0]);
			Assert.True(File.Exists(snapshot) && new FileInfo(snapshot).Length > 100, "no snapshot was written");
			Assert.Equal(0, Environment.ExitCode);
		}
		finally
		{
			if (File.Exists(snapshot)) File.Delete(snapshot);
		}
	}
}
