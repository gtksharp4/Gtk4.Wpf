using System;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Threading;
using Gtk4.WinUI.Tests;

/// <summary>Owns the single thread GTK is initialised on (STA on Windows, thread 0 on macOS).</summary>
sealed class GtkFixture
{
	static readonly Lazy<GtkFixture> _instance =
		new Lazy<GtkFixture>(() => new GtkFixture(), LazyThreadSafetyMode.ExecutionAndPublication);

	public static GtkFixture Instance => _instance.Value;

	readonly BlockingCollection<Action> _queue;
	int _gtkThreadId = -1;
	bool _initialised;

	/// <summary>Why GTK could not be brought up, or null if it is running.</summary>
	public string? UnavailableReason { get; }

	GtkFixture()
	{
		var reason = DisplayUnavailableReason();
		if (reason != null)
		{
			_queue = new BlockingCollection<Action>();
			UnavailableReason = reason;
			return;
		}

		if (GtkThreadBridge.Queue != null)
		{
			_queue = GtkThreadBridge.Queue;
			Marshal(() =>
			{
				_gtkThreadId = Environment.CurrentManagedThreadId;
				reason = Init();
				_initialised = reason == null;
			});
			UnavailableReason = reason;
			return;
		}

		_queue = new BlockingCollection<Action>();
		var ready = new ManualResetEventSlim();
		var thread = new Thread(() =>
		{
			_gtkThreadId = Environment.CurrentManagedThreadId;
			try { reason = Init(); _initialised = reason == null; }
			finally { ready.Set(); }
			if (reason != null) return;
			foreach (var work in _queue.GetConsumingEnumerable())
				work();
		}) { IsBackground = true, Name = "WinUIGtk" };
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			thread.SetApartmentState(ApartmentState.STA);
		thread.Start();
		ready.Wait();
		UnavailableReason = reason;
	}

	static string? Init()
	{
		try
		{
			// The layer's init, as Application.Start does: GTK plus the dispatcher and DispatcherTimer bridges to
			// the GLib loop. A bare Gtk.Application.Init left the timers on their fire-once default until some
			// test started an Application, so timer-driven behaviour depended on test order.
			System.Windows.Application.InitGtk();
			return null;
		}
		catch (DllNotFoundException e) { return NoRuntime(e.Message); }
		catch (TypeInitializationException e) when (e.InnerException is DllNotFoundException inner)
		{
			return NoRuntime(inner.Message);
		}
	}

	public void AssertOnGtkThread()
	{
		if (_gtkThreadId != Environment.CurrentManagedThreadId)
			throw new InvalidOperationException("GTK was used off the GTK thread: wrap the test body in Run(() => ...).");
	}

	public void Invoke(Action action)
	{
		ExceptionDispatchInfo? error = null;
		Marshal(() =>
		{
			try { action(); }
			catch (Exception e) { error = ExceptionDispatchInfo.Capture(e); }
		});
		error?.Throw();
	}

	public T Invoke<T>(Func<T> func)
	{
		T result = default!;
		Invoke(() => { result = func(); });
		return result;
	}

	void Marshal(Action work)
	{
		using var done = new ManualResetEventSlim();
		_queue.Add(() =>
		{
			try
			{
				try { work(); }
				finally
				{
					// Drain the pending GTK events before the caller resumes: a drain after done.Set ran timers
					// (the composition clock) on this thread while the next test changed the same state off it.
					for (int i = 0; i < 20 && _initialised && Gtk.Application.EventsPending(); i++)
						Gtk.Application.RunIteration(false);
				}
			}
			finally { done.Set(); }
		});
		done.Wait();
	}

	static string? DisplayUnavailableReason()
	{
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
			return null;
		if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"))
			|| !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
			return null;
		return "No DISPLAY. Run under xvfb-run -a dotnet test ... for headless GTK tests.";
	}

	static string NoRuntime(string detail) =>
		"Native GTK 4 runtime not available: " + detail
		+ ". On Linux install libgtk-4-1; on Windows install a GTK 4 runtime on PATH.";
}
