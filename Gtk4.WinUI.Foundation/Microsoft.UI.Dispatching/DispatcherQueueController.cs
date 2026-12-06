using System;
using System.Threading;
using System.Windows.Threading;
using global::Windows.Foundation;

namespace Microsoft.UI.Dispatching;

/// <summary>Creates a <see cref="DispatcherQueue"/> on a thread and shuts it down.</summary>
public sealed class DispatcherQueueController
{
	readonly DispatcherQueue _queue;

	DispatcherQueueController(DispatcherQueue queue)
	{
		_queue = queue;
	}

	public DispatcherQueue DispatcherQueue => _queue;

	/// <summary>
	/// Starts a background thread that owns a new queue and pumps it until the queue is shut down; the call returns
	/// once the queue exists.
	/// </summary>
	public static DispatcherQueueController CreateOnDedicatedThread()
	{
		DispatcherQueue? queue = null;
		Exception? failure = null;
		using var ready = new ManualResetEventSlim();
		var thread = new Thread(() =>
		{
			try
			{
				queue = DispatcherQueue.CreateForCurrentThread();
				// An empty frame marks the dispatcher as pumping, so other threads queue to it instead of running inline.
				Dispatcher.PushFrame(new DispatcherFrame { Continue = false });
			}
			catch (Exception e)
			{
				failure = e;
			}
			finally
			{
				ready.Set();
			}
			if (failure == null)
				Dispatcher.Run();
		}) { IsBackground = true, Name = "DispatcherQueue" };
		thread.Start();
		ready.Wait();
		if (failure != null)
			throw failure;
		return new DispatcherQueueController(queue!);
	}

	/// <summary>Creates the queue of the calling thread; the thread pumps it itself (see <see cref="DispatcherQueue.RunEventLoop()"/>).</summary>
	/// <exception cref="UnauthorizedAccessException">The thread already has a queue.</exception>
	public static DispatcherQueueController CreateOnCurrentThread()
	{
		if (DispatcherQueue.GetForCurrentThread() != null)
			throw new UnauthorizedAccessException("The calling thread already has a DispatcherQueue.");
		return new DispatcherQueueController(DispatcherQueue.CreateForCurrentThread());
	}

	/// <summary>
	/// Shuts the queue down: the starting events are raised (their deferrals delay it), the loops end, pending work
	/// is aborted and the completed events are raised. The operation completes after that. Shutting down a queue
	/// of a thread that never pumps it needs the owning thread to call this.
	/// </summary>
	public IAsyncAction ShutdownQueueAsync()
	{
		if (_queue.IsShutdownCompleted)
			return Async.FromTask(_queue.ShutdownTask);
		if (_queue.HasThreadAccess)
			_queue.BeginShutdown();
		else
			_queue.Dispatcher.BeginInvoke(() => _queue.BeginShutdown(), DispatcherPriority.Send);
		return Async.FromTask(_queue.ShutdownTask);
	}

	/// <summary>
	/// Shuts the queue down and returns when it finished. On the queue's own thread the thread pumps while it waits
	/// for deferrals; on another thread the caller blocks.
	/// </summary>
	public void ShutdownQueue()
	{
		if (_queue.IsShutdownCompleted)
			return;
		if (!_queue.HasThreadAccess)
		{
			_ = ShutdownQueueAsync();
			_queue.ShutdownTask.Wait();
			return;
		}
		_queue.BeginShutdown();
		if (_queue.IsShutdownCompleted)
			return;
		var frame = new DispatcherFrame();
		_queue.OnShutdownCompleted(() => frame.Continue = false);
		Dispatcher.PushFrame(frame);
	}
}
