using System;
using System.Windows.Threading;
using Windows.Foundation;

namespace Microsoft.UI.Dispatching;

public sealed class DispatcherQueueTimer
{
	readonly DispatcherQueue _queue;
	readonly DispatcherTimer _timer = new DispatcherTimer { Priority = DispatcherPriority.Normal };

	internal DispatcherQueueTimer(DispatcherQueue queue)
	{
		_queue = queue;
		_timer.Tick += OnTick;
	}

	public TimeSpan Interval
	{
		get => _timer.Interval;
		set => _timer.Interval = value;
	}

	public bool IsRepeating { get; set; } = true;

	public bool IsRunning => _timer.IsEnabled;

	public event TypedEventHandler<DispatcherQueueTimer, object>? Tick;

	public void Start()
	{
		if (!_queue.HasThreadAccess)
			throw new InvalidOperationException("The timer must be started on its queue's thread.");
		_timer.Start();
	}

	public void Stop() => _timer.Stop();

	void OnTick(object? sender, EventArgs e)
	{
		if (!IsRepeating)
			_timer.Stop();
		Tick?.Invoke(this, null!);
	}
}
