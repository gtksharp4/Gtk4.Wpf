using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;

namespace Gtk4.WinUI.Tests;

/// <summary>Standard xUnit entry point, or the thread-0 runner GTK 4's Quartz backend needs on macOS.</summary>
static class Program
{
	[STAThread]
	static int Main(string[] args)
	{
		if (args.Any(a => a == "--server" || a == "--internal-msbuild-node"))
			return global::Xunit.MicrosoftTestingPlatform.TestPlatformTestFramework
				.RunAsync(args, SelfRegisteredExtensions.AddSelfRegisteredExtensions)
				.GetAwaiter().GetResult();

		bool threadZero = OperatingSystem.IsMacOS() || Environment.GetEnvironmentVariable("XF_GTK_MAC_RUNNER") == "1";
		if (!threadZero)
			return global::Xunit.Runner.InProc.SystemConsole.ConsoleRunner.Run(args).GetAwaiter().GetResult();

		GtkThreadBridge.Queue = new BlockingCollection<Action>();
		int exit = 0;
		var finished = new ManualResetEventSlim();
		var worker = new Thread(() =>
		{
			try { exit = global::Xunit.Runner.InProc.SystemConsole.ConsoleRunner.Run(args).GetAwaiter().GetResult(); }
			catch (Exception e)
			{
				Console.Error.WriteLine("MacRunner: the test runner crashed: " + e);
				exit = 1;
			}
			finally
			{
				GtkThreadBridge.Queue!.CompleteAdding();
				finished.Set();
			}
		}) { IsBackground = true, Name = "xunit" };
		worker.Start();
		GtkThreadBridge.RunLoop();
		finished.Wait();
		return exit;
	}
}
