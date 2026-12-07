using System;
using System.Diagnostics;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Waits for a value to stop changing instead of sleeping a fixed time: the loop is iterated until the signature has
/// been the same for the quiet period, which holds on a loaded machine as long as frames are being processed.
/// </summary>
static class TextSettle
{
	public static bool Until(Func<object?> signature, int quietMs = 250, int timeoutMs = 15000)
	{
		object? last = null;
		bool first = true;
		var quiet = Stopwatch.StartNew();
		return LayoutHarness.Pump(() =>
		{
			var current = signature();
			if (first || !Equals(current, last))
			{
				first = false;
				last = current;
				quiet.Restart();
				return false;
			}
			return quiet.ElapsedMilliseconds >= quietMs;
		}, timeoutMs);
	}
}
