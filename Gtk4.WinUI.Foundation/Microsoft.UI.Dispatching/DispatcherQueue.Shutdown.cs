using System;
using System.Threading.Tasks;
using System.Windows.Threading;
using global::Windows.Foundation;

namespace Microsoft.UI.Dispatching;

public sealed partial class DispatcherQueue
{
	readonly TaskCompletionSource<bool> _shutdownDone =
		new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
	bool _shutdownRequested;
	bool _shutdownCompleted;
	Action? _shutdownCompletedCallbacks;

	/// <summary>Raised on the queue's thread before the queue shuts down; a handler may delay it with a deferral.</summary>
	public event TypedEventHandler<DispatcherQueue, DispatcherQueueShutdownStartingEventArgs>? ShutdownStarting;

	/// <summary>Raised on the queue's thread once the queue is shut down and its pending work aborted.</summary>
	public event TypedEventHandler<DispatcherQueue, object>? ShutdownCompleted;

	/// <summary>
	/// Raised just before <see cref="ShutdownStarting"/>, to let the UI framework shut down first. The layer has no
	/// separate framework phase: the events are raised in the order framework-starting, starting, completed,
	/// framework-completed, on the queue's thread.
	/// </summary>
	public event TypedEventHandler<DispatcherQueue, DispatcherQueueShutdownStartingEventArgs>? FrameworkShutdownStarting;

	public event TypedEventHandler<DispatcherQueue, object>? FrameworkShutdownCompleted;

	internal bool IsShutdownCompleted => _shutdownCompleted;

	internal Task ShutdownTask => _shutdownDone.Task;

	void HookShutdown()
	{
		_dispatcher.ShutdownStarted += (_, _) =>
		{
			// The dispatcher was shut down directly: tell the handlers, but they cannot delay it any more.
			if (!_shutdownRequested)
			{
				_shutdownRequested = true;
				RaiseStarting(new ShutdownGate(() => { }));
			}
		};
		_dispatcher.ShutdownFinished += (_, _) => CompleteShutdown();
	}

	/// <summary>Registers a callback for the end of the shutdown (queue's thread).</summary>
	internal void OnShutdownCompleted(Action callback) => _shutdownCompletedCallbacks += callback;

	void RaiseStarting(ShutdownGate gate)
	{
		var args = new DispatcherQueueShutdownStartingEventArgs(gate);
		try
		{
			FrameworkShutdownStarting?.Invoke(this, args);
			ShutdownStarting?.Invoke(this, args);
		}
		finally
		{
			gate.Release();
		}
	}

	/// <summary>
	/// Starts the shutdown on the queue's thread: raises the starting events, waits for their deferrals and then
	/// shuts the dispatcher down. Later calls return the same task.
	/// </summary>
	internal Task BeginShutdown()
	{
		_dispatcher.VerifyAccess();
		if (_shutdownRequested)
			return _shutdownDone.Task;
		_shutdownRequested = true;
		RaiseStarting(new ShutdownGate(() =>
		{
			if (_dispatcher.CheckAccess())
				_dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
			else
				_dispatcher.BeginInvoke(() => _dispatcher.BeginInvokeShutdown(DispatcherPriority.Send), DispatcherPriority.Send);
		}));
		return _shutdownDone.Task;
	}

	void CompleteShutdown()
	{
		if (_shutdownCompleted)
			return;
		_shutdownCompleted = true;
		try
		{
			ShutdownCompleted?.Invoke(this, null!);
			FrameworkShutdownCompleted?.Invoke(this, null!);
		}
		finally
		{
			if (ReferenceEquals(_current, this))
				_current = null;
			_shutdownCompletedCallbacks?.Invoke();
			_shutdownDone.TrySetResult(true);
		}
	}
}
