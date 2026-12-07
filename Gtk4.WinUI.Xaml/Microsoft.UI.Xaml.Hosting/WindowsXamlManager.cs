using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Dispatching;
using global::Windows.Foundation;

namespace Microsoft.UI.Xaml.Hosting;

/// <summary>
/// Lets a thread use XAML without an <see cref="Application"/> (an app that hosts XAML in a window of its own).
/// <see cref="InitializeForCurrentThread"/> gives the thread a <see cref="DispatcherQueue"/> when it has none, and a
/// manager per call. When the last manager of a thread is disposed, or the thread's queue starts its framework shutdown
/// (<see cref="DispatcherQueue.FrameworkShutdownStarting"/>), every manager of the thread raises
/// <see cref="XamlShutdownCompleted"/> once; a deferral taken from the arguments during the queue's shutdown delays that
/// shutdown, after a plain dispose there is nothing to delay.
/// </summary>
public sealed class WindowsXamlManager : IDisposable
{
	sealed class ThreadState
	{
		public DispatcherQueue Queue = null!;
		public TypedEventHandler<DispatcherQueue, DispatcherQueueShutdownStartingEventArgs>? Handler;
		public readonly List<WindowsXamlManager> Managers = new List<WindowsXamlManager>();
	}

	[ThreadStatic]
	static ThreadState? _state;

	readonly ThreadState _owner;
	bool _disposed;
	bool _raised;
	TypedEventHandler<WindowsXamlManager, XamlShutdownCompletedOnThreadEventArgs>? _shutdownCompleted;

	WindowsXamlManager(ThreadState owner)
	{
		_owner = owner;
	}

	/// <summary>Initializes XAML for the calling thread; each call returns a manager that is disposed on its own.</summary>
	public static WindowsXamlManager InitializeForCurrentThread()
	{
		var state = _state;
		if (state == null)
		{
			state = new ThreadState
			{
				Queue = DispatcherQueue.GetForCurrentThread() ?? DispatcherQueue.CreateForCurrentThread(),
			};
			var captured = state;
			state.Handler = (queue, args) =>
			{
				foreach (var manager in captured.Managers.ToArray())
					manager.RaiseShutdownCompleted(() => args.GetDeferral());
			};
			state.Queue.FrameworkShutdownStarting += state.Handler;
			_state = state;
		}
		var result = new WindowsXamlManager(state);
		state.Managers.Add(result);
		return result;
	}

	/// <summary>The manager of the calling thread, or null when XAML is not initialized on it.</summary>
	public static WindowsXamlManager GetForCurrentThread() => _state?.Managers.FirstOrDefault(m => !m._disposed)!;

	public event TypedEventHandler<WindowsXamlManager, XamlShutdownCompletedOnThreadEventArgs> XamlShutdownCompletedOnThread
	{
		add => _shutdownCompleted += value;
		remove => _shutdownCompleted -= value;
	}

	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		var state = _owner;
		if (state.Managers.Any(m => !m._disposed))
			return;
		var all = state.Managers.ToArray();
		state.Managers.Clear();
		state.Queue.FrameworkShutdownStarting -= state.Handler;
		if (ReferenceEquals(_state, state))
			_state = null;
		// Raised from the queue, after Dispose returned, when the queue can still run it.
		state.Queue.TryEnqueue(DispatcherQueuePriority.Low, () =>
		{
			foreach (var manager in all)
				manager.RaiseShutdownCompleted(null);
		});
	}

	void RaiseShutdownCompleted(Func<Deferral>? deferralSource)
	{
		if (_raised)
			return;
		_raised = true;
#if !GTK4_UWP
		_shutdownCompleted?.Invoke(this, new XamlShutdownCompletedOnThreadEventArgs(deferralSource));
#endif
	}
}

public sealed class XamlShutdownCompletedOnThreadEventArgs
{
	readonly Func<Deferral>? _source;

	internal XamlShutdownCompletedOnThreadEventArgs(Func<Deferral>? source)
	{
		_source = source;
	}

	/// <summary>Delays the shutdown of the thread's <see cref="DispatcherQueue"/> until it completes.</summary>
	public Deferral GetDispatcherQueueDeferral() => _source?.Invoke() ?? new Deferral(() => { });
}
