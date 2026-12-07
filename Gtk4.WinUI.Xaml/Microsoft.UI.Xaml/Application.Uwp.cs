using System;
using Windows.ApplicationModel;

namespace Windows.UI.Xaml;

public partial class Application
{
	/// <summary>
	/// Raised on the application when the app is about to be suspended (the layer has no suspension; the last window
	/// closing is the one moment the app model would suspend or terminate it). Handlers may take a deferral.
	/// </summary>
	public event SuspendingEventHandler Suspending
	{
		add => _suspending += value;
		remove => _suspending -= value;
	}

	/// <summary>Never raised: nothing suspends the process, see <see cref="Suspending"/>.</summary>
	public event EventHandler<object> Resuming
	{
		add => _resuming += value;
		remove => _resuming -= value;
	}

	SuspendingEventHandler? _suspending;
	EventHandler<object>? _resuming;

	/// <summary>How long handlers may defer <see cref="Suspending"/> before the app is ended (UWP gives about five seconds).</summary>
	internal static TimeSpan SuspendingDeadline { get; set; } = TimeSpan.FromSeconds(5);

	global::System.Threading.Timer? _suspendTimer;

	/// <summary>
	/// UWP: the last window closing suspends the app (<see cref="Suspending"/>, deferrals honoured) and then ends the
	/// process: the loop quits once every deferral has completed, or at the deadline. An explicit
	/// <see cref="Exit"/> does not raise <see cref="Suspending"/>.
	/// </summary>
	bool ShouldExitOnLastWindowClose()
	{
		var handlers = _suspending;
		if (_exiting || handlers == null)
			return true;
		var ui = global::System.Windows.Threading.Dispatcher.CurrentDispatcher;
		// A deferral completes on any thread; the application's state belongs to the UI thread.
		Action exitOnUi = () => ui.BeginInvoke(new Action(Exit), global::System.Windows.Threading.DispatcherPriority.Normal);
		var operation = new SuspendingOperation(DateTimeOffset.Now.Add(SuspendingDeadline), exitOnUi);
		handlers(this, new SuspendingEventArgs(operation));
		if (operation.PendingDeferrals == 0)
			return true;
		// A deferral still open exits the application when it completes, or when the deadline passes.
		_suspendTimer = new global::System.Threading.Timer(_ => exitOnUi(), null, SuspendingDeadline, global::System.Threading.Timeout.InfiniteTimeSpan);
		return false;
	}
}

public partial class Application
{
	/// <summary>Never called: the layer starts the app through <see cref="OnLaunched"/> only (no activation by file, protocol or share).</summary>
	protected virtual void OnActivated(global::Windows.ApplicationModel.Activation.IActivatedEventArgs args)
	{
	}

	/// <summary>Never called: the layer has no file type associations, see <see cref="OnActivated"/>.</summary>
	protected virtual void OnFileActivated(global::Windows.ApplicationModel.Activation.FileActivatedEventArgs args)
	{
	}
}
