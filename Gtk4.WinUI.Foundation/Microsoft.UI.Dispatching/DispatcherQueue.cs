using System;
using System.Threading;
using System.Windows.Threading;

namespace Microsoft.UI.Dispatching;

public delegate void DispatcherQueueHandler();

public enum DispatcherQueuePriority
{
	Low = -10,
	Normal = 0,
	High = 10,
}

/// <summary>The WinUI view of a thread's dispatcher; backed by the WindowsBase <see cref="Dispatcher"/>.</summary>
public sealed partial class DispatcherQueue
{
	[ThreadStatic]
	static DispatcherQueue? _current;

	readonly Dispatcher _dispatcher;

	DispatcherQueue(Dispatcher dispatcher)
	{
		_dispatcher = dispatcher;
		HookShutdown();
	}

	/// <summary>The queue of the calling thread, or null when the thread has none.</summary>
	public static DispatcherQueue? GetForCurrentThread() => _current;

	public bool HasThreadAccess => _dispatcher.CheckAccess();

	internal Dispatcher Dispatcher => _dispatcher;

	/// <summary>Creates the calling thread's queue (once) over its dispatcher.</summary>
	internal static DispatcherQueue CreateForCurrentThread() =>
		_current ??= new DispatcherQueue(Dispatcher.CurrentDispatcher);

	/// <summary>Test hook: forgets the calling thread's queue.</summary>
	internal static void ResetCurrentThread() => _current = null;

	public bool TryEnqueue(DispatcherQueueHandler callback) => TryEnqueue(DispatcherQueuePriority.Normal, callback);

	public bool TryEnqueue(DispatcherQueuePriority priority, DispatcherQueueHandler callback)
	{
		if (callback == null) throw new ArgumentNullException(nameof(callback));
		if (IsShutdownCompleted)
			return false;
		var level = priority switch
		{
			DispatcherQueuePriority.High => DispatcherPriority.Send,
			DispatcherQueuePriority.Low => DispatcherPriority.Background,
			_ => DispatcherPriority.Normal,
		};
		try
		{
			_dispatcher.BeginInvoke(() => callback(), level);
			return true;
		}
		catch (InvalidOperationException)
		{
			return false;
		}
	}

	public DispatcherQueueTimer CreateTimer() => new DispatcherQueueTimer(this);
}

/// <summary>Posts to a <see cref="DispatcherQueue"/>, as the generated Main installs it.</summary>
public class DispatcherQueueSynchronizationContext : SynchronizationContext
{
	readonly DispatcherQueue _queue;

	public DispatcherQueueSynchronizationContext(DispatcherQueue dispatcherQueue)
	{
		_queue = dispatcherQueue ?? throw new ArgumentNullException(nameof(dispatcherQueue));
	}

	public override void Post(SendOrPostCallback d, object? state) => _queue.TryEnqueue(() => d(state));

	public override void Send(SendOrPostCallback d, object? state)
	{
		if (_queue.HasThreadAccess)
		{
			d(state);
			return;
		}
		_queue.Dispatcher.Invoke(() => d(state));
	}

	public override SynchronizationContext CreateCopy() => new DispatcherQueueSynchronizationContext(_queue);
}
