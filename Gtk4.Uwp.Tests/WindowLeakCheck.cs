using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Xunit.v3;

[assembly: WindowLeakCheck]

/// <summary>
/// Accounts for the GTK toplevel windows a test leaves alive and destroys the shown ones, so they cannot pile up in a
/// long run (see the same check in Gtk4.PresentationFramework.Tests). The per-class totals go to stderr when the run
/// ends and to the file named by XF_GTK_LEAK_REPORT, if set. Shared by source with Gtk4.Uwp.Testing.Tests, which
/// supplies <c>LeakHost</c>.
/// </summary>
/// <remarks>
/// Windows a test creates in its constructor exist before <c>Before</c> runs and are closed by <c>Dispose</c> after
/// <c>After</c>, so a snapshot per test would miss them or count them too early. A window is leaked when it was
/// alive at the end of test N (<c>After</c>) and is still alive when test N+1 has been constructed.
/// A "hidden" window was never shown or is a helper the product caches for the process; it is counted, not destroyed.
/// The last test of a run is not accounted. On Windows two hidden toplevels are reported (AppModelTests, UwpSmokeTests);
/// they are most likely the lazily created Window.Current replacement after a test closed it, never shown. Not traced
/// further.
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly)]
sealed class WindowLeakCheckAttribute : BeforeAfterTestAttribute
{
	public override void Before(MethodInfo methodUnderTest, IXunitTest test) => LeakLedger.Begin();

	public override void After(MethodInfo methodUnderTest, IXunitTest test) =>
		LeakLedger.End(methodUnderTest.DeclaringType?.FullName ?? "?");
}

static class LeakLedger
{
	static readonly object _lock = new object();
	static readonly Dictionary<string, (int Tests, int Visible, int Hidden)> _byClass =
		new Dictionary<string, (int, int, int)>();
	// Toplevels alive at the end of the previous test and the ones already accounted (or present at the start).
	// The wrappers keep the native windows referenced, so the address of a window destroyed by Dispose cannot be reused
	// by one the next constructor creates and be taken for a survivor.
	static List<Gtk.Window>? _endOfPrevious;
	static string? _previousClass;
	static readonly HashSet<IntPtr> _known = new HashSet<IntPtr>();
	static readonly List<Gtk.Window> _knownRefs = new List<Gtk.Window>();
	static bool _hooked;
	static int _ended;

	static bool Active => LeakHost.Available;

	public static void Begin()
	{
		if (!Active) return;
		var survivors = _endOfPrevious;
		var className = _previousClass;
		_endOfPrevious = null;
		_previousClass = null;
		var (visible, hidden) = LeakHost.Invoke(() =>
		{
			var alive = Gtk.Window.ListToplevels().ToList();
			if (survivors == null)
			{
				// First test: whatever exists now belongs to the harness.
				foreach (var w in alive) { _known.Add(w.Handle); _knownRefs.Add(w); }
				return (0, 0);
			}
			var survivorHandles = survivors.Select(w => w.Handle).ToHashSet();
			int v = 0, h = 0;
			foreach (var w in alive)
			{
				if (!survivorHandles.Contains(w.Handle) || !_known.Add(w.Handle)) continue;
				if (!w.IsVisible) _knownRefs.Add(w);
				if (!w.IsVisible) { h++; continue; }
				v++;
				_known.Remove(w.Handle);
				try { w.Destroy(); }
				catch (Exception e) { Console.Error.WriteLine("WindowLeakCheck: destroy failed: " + e.Message); }
			}
			return (v, h);
		});
		if (className == null) return;
		lock (_lock)
		{
			if (!_hooked)
			{
				_hooked = true;
				AppDomain.CurrentDomain.ProcessExit += (_, _) => Report();
			}
			_byClass.TryGetValue(className, out var s);
			_byClass[className] = (s.Tests + 1, s.Visible + visible, s.Hidden + hidden);
			if (++_ended % 250 == 0)
				Report(stderr: false);
		}
	}

	public static void End(string className)
	{
		if (!Active) return;
		_endOfPrevious = LeakHost.Invoke(() => Gtk.Window.ListToplevels().ToList());
		_previousClass = className;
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
