namespace WinUIReferenceCapture;

public sealed record ForegroundSample(string Label, long Hwnd, string Class, string Title, uint Pid, DateTime Utc);

/// <summary>Records GetForegroundWindow before, during and after a capture, to prove nothing took the focus.</summary>
public sealed class ForegroundLog : IDisposable
{
	readonly List<ForegroundSample> _samples = new();
	readonly object _gate = new();
	readonly CancellationTokenSource _cts = new();
	readonly Task _poller;
	long _last;

	public ForegroundLog()
	{
		Sample("start");
		_poller = Task.Run(async () =>
		{
			while (!_cts.IsCancellationRequested)
			{
				await Task.Delay(100).ConfigureAwait(false);
				var current = (long)NativeMethods.GetForegroundWindow();
				if (current != Volatile.Read(ref _last))
				{
					Sample("changed");
				}
			}
		});
	}

	public IReadOnlyList<ForegroundSample> Samples
	{
		get
		{
			lock (_gate)
			{
				return _samples.ToList();
			}
		}
	}

	/// <summary>The launched app's process id; set right after the launch.</summary>
	public uint AppPid { get; set; }

	/// <summary>True when a window of the launched app was ever the foreground window: the failure condition.</summary>
	public bool AppTookForeground => AppPid != 0 && Samples.Any(s => s.Pid == AppPid);

	/// <summary>Foreground flips to other processes (other programs the user or other tools run); informational.</summary>
	public bool ForegroundChangedByOthers
	{
		get
		{
			var all = Samples;
			return all.Any(s => s.Hwnd != all[0].Hwnd && s.Pid != AppPid);
		}
	}

	public void Sample(string label)
	{
		// Always read the user's (input) desktop: pool threads never call SetThreadDesktop.
		Task.Run(() => SampleCore(label)).Wait();
	}

	void SampleCore(string label)
	{
		var hwnd = NativeMethods.GetForegroundWindow();
		NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
		// Titles of other programs' windows are private: only the launched app's title is recorded.
		var title = pid != 0 && pid == AppPid ? NativeMethods.Text(hwnd) : "(other process)";
		var sample = new ForegroundSample(label, (long)hwnd, NativeMethods.ClassName(hwnd), title, pid, DateTime.UtcNow);
		lock (_gate)
		{
			_samples.Add(sample);
		}

		Volatile.Write(ref _last, (long)hwnd);
	}

	public void Dispose()
	{
		_cts.Cancel();
		try
		{
			_poller.Wait(1000);
		}
		catch (AggregateException)
		{
			// Cancelled.
		}

		_cts.Dispose();
	}
}
