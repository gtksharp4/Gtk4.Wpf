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

	/// <summary>
	/// UWP: the last window closing suspends the app (<see cref="Suspending"/>, deferrals honoured) and then ends the
	/// process: the loop quits once every deferral has completed.
	/// </summary>
	bool ShouldExitOnLastWindowClose()
	{
		var handlers = _suspending;
		if (handlers == null)
			return true;
		var operation = new SuspendingOperation(DateTimeOffset.Now.AddSeconds(5), Exit);
		handlers(this, new SuspendingEventArgs(operation));
		// A deferral still open exits the application when it completes; none open exits now.
		return operation.PendingDeferrals == 0;
	}
}
