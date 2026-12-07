using System;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.ApplicationModel.Core;
using Windows.Foundation;
using Windows.System;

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

public enum CoreAcceleratorKeyEventType
{
	Character = 2,
	SystemCharacter = 6,
	DeadCharacter = 3,
	SystemDeadCharacter = 7,
	KeyDown = 0,
	KeyUp = 1,
	SystemKeyDown = 4,
	SystemKeyUp = 5,
	UnicodeCharacter = 8,
}

/// <summary>
/// The UWP dispatcher of a view, over the same GTK main loop (WindowsBase <see cref="Dispatcher"/>) as the thread's
/// <c>Windows.System.DispatcherQueue</c>. A callback always runs later on the UI thread, also when queued from it.
/// The layer has one UI thread for every view: the dispatcher of a secondary view (<c>CoreApplication.CreateNewView</c>)
/// shares that thread and only makes <c>Window.Current</c> and <c>ApplicationView.GetForCurrentView</c> answer for its
/// view while its callbacks (and the continuations of their awaits) run.
/// </summary>
public sealed class CoreDispatcher
{
	readonly Dispatcher _dispatcher;
	readonly CoreApplicationView? _view;
	bool _quit;

	[ThreadStatic]
	static CoreDispatcher? _forThread;

	/// <summary>The dispatcher of the calling thread (one per thread, over the thread's WindowsBase dispatcher).</summary>
	internal static CoreDispatcher ForCurrentThread()
	{
		var dispatcher = Dispatcher.CurrentDispatcher;
		if (_forThread == null || !ReferenceEquals(_forThread._dispatcher, dispatcher))
			_forThread = new CoreDispatcher(dispatcher, null);
		return _forThread;
	}

	/// <summary>The dispatcher of the view whose callback is running, else the one of the calling thread.</summary>
	internal static CoreDispatcher ForCurrentScope() =>
		Windows.UI.Xaml.Window.ScopedView?.Dispatcher ?? ForCurrentThread();

	internal CoreDispatcher(Dispatcher dispatcher, CoreApplicationView? view)
	{
		_dispatcher = dispatcher;
		_view = view;
	}

	/// <summary>The priority of the callback that is running; it is Normal outside one.</summary>
	public CoreDispatcherPriority CurrentPriority { get; set; } = CoreDispatcherPriority.Normal;

	public bool HasThreadAccess => _dispatcher.CheckAccess();

	/// <summary>
	/// Raised, before the key events of the window, for the keys of the keyboard (KeyDown, KeyUp and their system
	/// forms while Alt is down); typed characters are not raised here, they go to <c>CoreWindow.CharacterReceived</c>.
	/// A handler that sets Handled keeps the key from the window and the elements.
	/// </summary>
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

	public IAsyncAction RunIdleAsync(IdleDispatchedHandler agileCallback)
	{
		if (agileCallback == null)
			throw new ArgumentNullException(nameof(agileCallback));
		return RunAsync(CoreDispatcherPriority.Idle, () => agileCallback(new IdleDispatchedHandlerArgs()));
	}

	public IAsyncOperation<bool> TryRunIdleAsync(IdleDispatchedHandler agileCallback)
	{
		if (agileCallback == null)
			throw new ArgumentNullException(nameof(agileCallback));
		return TryRunAsync(CoreDispatcherPriority.Idle, () => agileCallback(new IdleDispatchedHandlerArgs()));
	}

	/// <summary>
	/// Runs the pending work of the GTK main loop on the calling (UI) thread, as a nested loop. The all-pending options
	/// stop after 1000 iterations so that a source that re-arms itself (an animation) cannot hold the caller.
	/// </summary>
	public void ProcessEvents(CoreProcessEventsOption options)
	{
		if (!ReferenceEquals(Dispatcher.CurrentDispatcher, _dispatcher))
			throw new InvalidOperationException("ProcessEvents must be called on the thread of the dispatcher.");
		switch (options)
		{
			case CoreProcessEventsOption.ProcessOneIfPresent:
				if (GLib.MainContext.Pending())
					GLib.MainContext.Iteration(false);
				break;
			case CoreProcessEventsOption.ProcessAllIfPresent:
				DrainPending();
				break;
			case CoreProcessEventsOption.ProcessOneAndAllPending:
				GLib.MainContext.Iteration(true);
				DrainPending();
				break;
			case CoreProcessEventsOption.ProcessUntilQuit:
				_quit = false;
				while (!_quit)
					GLib.MainContext.Iteration(true);
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(options));
		}
	}

	/// <summary>Ends a <see cref="CoreProcessEventsOption.ProcessUntilQuit"/> loop running on this dispatcher.</summary>
	public void StopProcessEvents()
	{
		_quit = true;
		// A blocking iteration only returns when something runs; wake it when stopped from another thread.
		if (!HasThreadAccess)
			_dispatcher.BeginInvoke(new Action(() => { }), DispatcherPriority.Send);
	}

	public bool ShouldYield() => false;

	public bool ShouldYield(CoreDispatcherPriority priority) => false;

	static void DrainPending()
	{
		for (int i = 0; i < 1000 && GLib.MainContext.Pending(); i++)
			GLib.MainContext.Iteration(false);
	}

	void Post(CoreDispatcherPriority priority, Action action)
	{
		var level = priority switch
		{
			CoreDispatcherPriority.High => DispatcherPriority.Send,
			CoreDispatcherPriority.Low => DispatcherPriority.Background,
			CoreDispatcherPriority.Idle => DispatcherPriority.ApplicationIdle,
			_ => DispatcherPriority.Normal,
		};
		var view = _view;
		_dispatcher.BeginInvoke(new Action(() =>
		{
			var saved = CurrentPriority;
			CurrentPriority = priority;
			try
			{
				// The thread's own dispatcher is the main view's: its callbacks see the main window.
				var scope = view?.Window ?? Windows.UI.Xaml.Window.Main;
				if (scope == null || scope.IsClosed)
					action();
				else
					using (scope.EnterScope())
						action();
			}
			finally
			{
				CurrentPriority = saved;
			}
		}), level);
	}

	internal void RaiseAcceleratorKeyActivated(AcceleratorKeyEventArgs args) =>
		AcceleratorKeyActivated?.Invoke(this, args);
}

public sealed class AcceleratorKeyEventArgs
{
	internal AcceleratorKeyEventArgs(VirtualKey key, CorePhysicalKeyStatus status, CoreAcceleratorKeyEventType type)
	{
		VirtualKey = key;
		KeyStatus = status;
		EventType = type;
	}

	public bool Handled { get; set; }

	/// <summary>Always empty: the layer does not tell keyboards apart.</summary>
	public string DeviceId => string.Empty;

	public CoreAcceleratorKeyEventType EventType { get; }

	public CorePhysicalKeyStatus KeyStatus { get; }

	public VirtualKey VirtualKey { get; }
}
