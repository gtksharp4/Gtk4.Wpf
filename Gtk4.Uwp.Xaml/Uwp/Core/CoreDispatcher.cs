using System;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Foundation;

namespace Windows.UI.Core;

public delegate void DispatchedHandler();

public delegate void IdleDispatchedHandler(IdleDispatchedHandlerArgs e);

public sealed class IdleDispatchedHandlerArgs
{
	internal IdleDispatchedHandlerArgs()
	{
	}

	public bool IsDispatcherIdle => true;
}

public enum CoreDispatcherPriority
{
	Idle = -2,
	Low = -1,
	Normal = 0,
	High = 1,
}

public enum CoreProcessEventsOption
{
	ProcessOneAndAllPending = 0,
	ProcessOneIfPresent = 1,
	ProcessUntilQuit = 2,
	ProcessAllIfPresent = 3,
}

/// <summary>
/// The UWP dispatcher of a view, over the same GTK main loop (WindowsBase <see cref="Dispatcher"/>) as the thread's
/// <c>Windows.System.DispatcherQueue</c>. A callback always runs later on the UI thread, also when queued from it.
/// </summary>
public sealed class CoreDispatcher
{
	readonly Dispatcher _dispatcher;

	[ThreadStatic]
	static CoreDispatcher? _forThread;

	/// <summary>The dispatcher of the calling thread (one per thread, over the thread's WindowsBase dispatcher).</summary>
	internal static CoreDispatcher ForCurrentThread()
	{
		var dispatcher = Dispatcher.CurrentDispatcher;
		if (_forThread == null || !ReferenceEquals(_forThread._dispatcher, dispatcher))
			_forThread = new CoreDispatcher(dispatcher);
		return _forThread;
	}

	internal CoreDispatcher(Dispatcher dispatcher)
	{
		_dispatcher = dispatcher;
	}

	public CoreDispatcherPriority CurrentPriority { get; set; } = CoreDispatcherPriority.Normal;

	public bool HasThreadAccess => _dispatcher.CheckAccess();

	/// <summary>Raised for accelerator keys: not raised (the layer routes keys through the element tree only).</summary>
	public event TypedEventHandler<CoreDispatcher, AcceleratorKeyEventArgs>? AcceleratorKeyActivated;

	public IAsyncAction RunAsync(CoreDispatcherPriority priority, DispatchedHandler agileCallback)
	{
		if (agileCallback == null)
			throw new ArgumentNullException(nameof(agileCallback));
		var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		Post(priority, () =>
		{
			try
			{
				agileCallback();
				done.SetResult(true);
			}
			catch (Exception ex)
			{
				done.SetException(ex);
			}
		});
		return Async.FromTask((Task)done.Task);
	}

	public IAsyncOperation<bool> TryRunAsync(CoreDispatcherPriority priority, DispatchedHandler agileCallback)
	{
		if (agileCallback == null)
			throw new ArgumentNullException(nameof(agileCallback));
		var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		Post(priority, () =>
		{
			try
			{
				agileCallback();
				done.SetResult(true);
			}
			catch (Exception)
			{
				done.SetResult(false);
			}
		});
		return Async.FromTask(done.Task);
	}

	public IAsyncAction RunIdleAsync(IdleDispatchedHandler agileCallback) =>
		RunAsync(CoreDispatcherPriority.Idle, () => agileCallback(new IdleDispatchedHandlerArgs()));

	public IAsyncOperation<bool> TryRunIdleAsync(IdleDispatchedHandler agileCallback) =>
		TryRunAsync(CoreDispatcherPriority.Idle, () => agileCallback(new IdleDispatchedHandlerArgs()));

	/// <summary>The GTK loop is run by the application; there is no nested pump to enter.</summary>
	public void ProcessEvents(CoreProcessEventsOption options)
	{
		throw new NotSupportedException("CoreDispatcher.ProcessEvents: the GTK main loop is owned by Application.Start.");
	}

	public void StopProcessEvents()
	{
	}

	public bool ShouldYield() => false;

	public bool ShouldYield(CoreDispatcherPriority priority) => false;

	void Post(CoreDispatcherPriority priority, Action action)
	{
		var level = priority switch
		{
			CoreDispatcherPriority.High => DispatcherPriority.Send,
			CoreDispatcherPriority.Low => DispatcherPriority.Background,
			CoreDispatcherPriority.Idle => DispatcherPriority.ApplicationIdle,
			_ => DispatcherPriority.Normal,
		};
		_dispatcher.BeginInvoke(action, level);
	}

	internal void RaiseAcceleratorKeyActivated(AcceleratorKeyEventArgs args) => AcceleratorKeyActivated?.Invoke(this, args);
}

public sealed class AcceleratorKeyEventArgs
{
	internal AcceleratorKeyEventArgs()
	{
	}

	public bool Handled { get; set; }
}
