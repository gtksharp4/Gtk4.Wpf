using System;
using WpfTimer = System.Windows.Threading.DispatcherTimer;

namespace Microsoft.UI.Xaml;

/// <summary>A timer that raises <see cref="Tick"/> on the UI thread of the thread that created it.</summary>
public class DispatcherTimer
{
	readonly WpfTimer _timer = new WpfTimer();

	public DispatcherTimer()
	{
		_timer.Tick += (s, e) => Tick?.Invoke(this, null!);
	}

	/// <summary>The time between ticks. Changing it while the timer runs applies from the next tick.</summary>
	public TimeSpan Interval
	{
		get => _timer.Interval;
		set => _timer.Interval = value;
	}

	public bool IsEnabled => _timer.IsEnabled;

	public event EventHandler<object>? Tick;

	public void Start() => _timer.Start();

	public void Stop() => _timer.Stop();
}
