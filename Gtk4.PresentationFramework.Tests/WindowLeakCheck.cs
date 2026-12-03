using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Xunit.v3;

[assembly: WindowLeakCheck]

/// <summary>
/// Accounts for the GTK toplevel windows a test leaves alive, then destroys them so they cannot pile up (a full run
/// used to end with about 790 live windows and close to 3 GB of working set, and a late native crash in the GTK 4.22
/// cairo renderer was seen only on such a loaded process). The per-class totals are written to stderr when the run
/// ends and to the file named by XF_GTK_LEAK_REPORT, if set.
/// A test's windows are reaped when the next test begins, so the class Dispose can still close them; the last test of a run is not reaped.
/// A "hidden" window was never shown or is a cached helper.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
sealed class WindowLeakCheckAttribute : BeforeAfterTestAttribute
{
	public override void Before(MethodInfo methodUnderTest, IXunitTest test) => LeakLedger.Begin();

	public override void After(MethodInfo methodUnderTest, IXunitTest test) =>
		LeakLedger.End(methodUnderTest.DeclaringType?.FullName ?? "?");
}

static class LeakLedger
{
	// The reap is deferred to the next Begin: After runs before the class Dispose, which may still close the windows
	// the test showed, so they must not be counted or destroyed yet.
	static HashSet<IntPtr>? _before;
	static string? _pendingClass;
	static readonly object _lock = new object();
	static readonly Dictionary<string, (int Tests, int Visible, int Hidden)> _byClass =
		new Dictionary<string, (int, int, int)>();
	static bool _hooked;
	static int _ended;

	static bool Active => WpfGtkFixture.Instance.UnavailableReason == null;

	public static void Begin()
	{
		if (!Active) return;
		ReapPending();
		_before = WpfGtkFixture.Instance.Invoke(() => Gtk.Window.ListToplevels().Select(w => w.Handle).ToHashSet());
	}

	public static void End(string className)
	{
		if (!Active || _before == null) return;
		_pendingClass = className;
	}

	static void ReapPending()
	{
		var before = _before;
		var className = _pendingClass;
		_pendingClass = null;
		if (before == null || className == null) return;
		var (visible, hidden) = WpfGtkFixture.Instance.Invoke(() => Reap(before));
		lock (_lock)
		{
			if (!_hooked)
			{
				_hooked = true;
				AppDomain.CurrentDomain.ProcessExit += (_, _) => Report();
			}
			_byClass.TryGetValue(className, out var s);
			_byClass[className] = (s.Tests + 1, s.Visible + visible, s.Hidden + hidden);
			// A native crash skips ProcessExit, so also rewrite the report file now and then.
			if (++_ended % 250 == 0)
				Report(stderr: false);
		}
	}

	/// <summary>Destroys the shown toplevels that did not exist before the test; returns the shown and hidden counts.</summary>
	static (int Visible, int Hidden) Reap(HashSet<IntPtr> before)
	{
		int visible = 0, hidden = 0;
		foreach (var w in Gtk.Window.ListToplevels().Where(w => !before.Contains(w.Handle)).ToList())
		{
			// Hidden toplevels include never-presented helpers the product caches for the process (for example the
			// detached-source host), so only a window that is still shown is destroyed.
			if (!w.IsVisible)
			{
				hidden++;
				continue;
			}
			visible++;
			try { w.Destroy(); }
			catch (Exception e) { Console.Error.WriteLine("WindowLeakCheck: destroy failed: " + e.Message); }
		}
		return (visible, hidden);
	}

	/// <summary>Leaked toplevels per class, worst first.</summary>
	public static IReadOnlyList<(string Class, int Tests, int Visible, int Hidden)> Snapshot()
	{
		lock (_lock)
			return _byClass.Select(p => (p.Key, p.Value.Tests, p.Value.Visible, p.Value.Hidden))
				.OrderByDescending(t => t.Visible + t.Hidden).ThenBy(t => t.Key).ToList();
	}

	static void Report(bool stderr = true)
	{
		var rows = Snapshot().Where(r => r.Visible + r.Hidden > 0).ToList();
		var sb = new StringBuilder();
		sb.AppendLine($"WindowLeakCheck: {rows.Sum(r => r.Visible + r.Hidden)} toplevels leaked " +
			$"({rows.Sum(r => r.Visible)} still shown, {rows.Sum(r => r.Hidden)} hidden, not destroyed) " +
			$"in {rows.Count} classes");
		foreach (var r in rows)
			sb.AppendLine($"  {r.Visible + r.Hidden,5} ({r.Visible} shown)  {r.Class} ({r.Tests} tests)");
		if (stderr)
			Console.Error.Write(sb.ToString());
		var path = Environment.GetEnvironmentVariable("XF_GTK_LEAK_REPORT");
		if (!string.IsNullOrEmpty(path))
		{
			try { File.WriteAllText(path, sb.ToString()); }
			catch (IOException) { }
		}
	}
}
