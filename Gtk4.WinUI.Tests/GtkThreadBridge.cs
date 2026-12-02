using System;
using System.Collections.Concurrent;
using System.Threading;

namespace Gtk4.WinUI.Tests;

/// <summary>Lets a thread-0 runner (macOS) own the GTK thread.</summary>
static class GtkThreadBridge
{
	/// <summary>Set by the thread-0 runner; null where a background thread is used.</summary>
	public static BlockingCollection<Action>? Queue;

	static long _lastProgress = Environment.TickCount64;

	public static long IdleMilliseconds => Environment.TickCount64 - Interlocked.Read(ref _lastProgress);

	public static void RunLoop()
	{
		foreach (var work in Queue!.GetConsumingEnumerable())
		{
			Interlocked.Exchange(ref _lastProgress, Environment.TickCount64);
			try { work(); }
			catch (Exception e)
			{
				Console.Error.WriteLine("MacRunner: ignored a stray GTK-thread exception: " + e.Message);
			}
			finally { Interlocked.Exchange(ref _lastProgress, Environment.TickCount64); }
		}
	}
}
