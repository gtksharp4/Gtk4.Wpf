using System;
using System.Collections.Generic;
using System.Linq;
using global::Windows.ApplicationModel;
using global::Windows.ApplicationModel.Activation;
using global::Windows.ApplicationModel.Core;

namespace Windows.UI.Xaml;

// The app model of the UWP layer: the lifecycle events (Suspending, EnteredBackground, LeavingBackground), the
// activation kinds and the process end. Windows.UI.Xaml.Application is the UWP application class; the WinUI one has
// none of this, so this file belongs to the UWP assembly only.
public partial class Application
{
	SuspendingEventHandler? _suspending;
	EventHandler<object>? _resuming;
	EnteredBackgroundEventHandler? _enteredBackground;
	LeavingBackgroundEventHandler? _leavingBackground;
	bool _inBackground;
	bool _sessionEnded;
	bool _runEnded;
	ApplicationExecutionState _previousState;
	global::System.Threading.Timer? _suspendTimer;
	IDisposable? _signals;

	/// <summary>
	/// Raised on the application when the app is about to be suspended: the last window closed, or the session ends
	/// (SIGTERM or SIGHUP). The layer never suspends the process without ending it, so the app is ended once every
	/// deferral has completed or <see cref="SuspendingDeadline"/> has passed. Handlers may take a deferral; an explicit
	/// <see cref="Exit"/> does not raise it.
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

	/// <summary>
	/// Raised when no view of the app is visible any more (every window minimised or hidden), and before
	/// <see cref="Suspending"/> when the app ends. A deferral taken here is not awaited.
	/// </summary>
	public event EnteredBackgroundEventHandler EnteredBackground
	{
		add => _enteredBackground += value;
		remove => _enteredBackground -= value;
	}

	/// <summary>Raised when a view of a background app becomes visible again (a window is restored).</summary>
	public event LeavingBackgroundEventHandler LeavingBackground
	{
		add => _leavingBackground += value;
		remove => _leavingBackground -= value;
	}

	/// <summary>Stored: the layer has no mouse emulation for gamepads, so the pointer mode never changes anything.</summary>
	public ApplicationRequiresPointerMode RequiresPointerMode { get; set; }

	/// <summary>How long handlers may defer <see cref="Suspending"/> before the app is ended (UWP gives about five seconds).</summary>
	internal static TimeSpan SuspendingDeadline { get; set; } = TimeSpan.FromSeconds(5);

	/// <summary>Test seam: the command line the activation is decided from; null reads the process's own.</summary>
	internal static string[]? CommandLineOverride { get; set; }

	/// <summary>Test seam: the directory the manifest is read from; null reads the application directory.</summary>
	internal static string? ManifestDirectoryOverride { get; set; }

	/// <summary>Invoked when the app is activated other than by a plain launch (a protocol or a file type); does nothing.</summary>
	protected virtual void OnActivated(IActivatedEventArgs args)
	{
	}

	/// <summary>Invoked when the app is activated with files (they are the command line's existing files); does nothing.</summary>
	protected virtual void OnFileActivated(FileActivatedEventArgs args)
	{
	}

	/// <summary>Never called: the layer has no background task host (see <c>CoreApplication.BackgroundActivated</c>).</summary>
	protected virtual void OnBackgroundActivated(BackgroundActivatedEventArgs args)
	{
	}

	/// <summary>
	/// UWP: the last window closing suspends the app (<see cref="Suspending"/>, deferrals honoured) and then ends the
	/// process: the loop quits once every deferral has completed, or at the deadline.
	/// </summary>
	bool ShouldExitOnLastWindowClose()
	{
		if (_exiting)
			return true;
		return BeginSuspend();
	}

	/// <summary>
	/// Raises EnteredBackground (when not yet in the background) and Suspending; true when no deferral is open, so the
	/// caller ends the app at once. Otherwise the app is ended when the last deferral completes or at the deadline.
	/// </summary>
	bool BeginSuspend()
	{
		EnterBackgroundIfNeeded();
		if (_suspending == null && !CoreApplication.HasSuspendingHandlers)
			return true;
		var ui = global::System.Windows.Threading.Dispatcher.CurrentDispatcher;
		// A deferral completes on any thread; the application's state belongs to the UI thread.
		Action exitOnUi = () => ui.BeginInvoke(new Action(Exit), global::System.Windows.Threading.DispatcherPriority.Normal);
		var operation = new SuspendingOperation(DateTimeOffset.Now.Add(SuspendingDeadline), exitOnUi);
		var args = new SuspendingEventArgs(operation);
		_suspending?.Invoke(this, args);
		CoreApplication.RaiseSuspending(args);
		if (operation.PendingDeferrals == 0)
			return true;
		// A deferral still open exits the application when it completes, or when the deadline passes.
		_suspendTimer = new global::System.Threading.Timer(_ => exitOnUi(), null, SuspendingDeadline, global::System.Threading.Timeout.InfiniteTimeSpan);
		return false;
	}

	/// <summary>
	/// The session ends (the process got SIGTERM or SIGHUP): suspend the app, with deferrals, and end it as terminated
	/// by the system. Does nothing when the app is already ending.
	/// </summary>
	internal void EndSession()
	{
		if (_exiting)
			return;
		_sessionEnded = true;
		if (BeginSuspend())
			Exit();
	}

	// Called when a window is shown, hidden, minimised or restored.
	internal void NotifyViewVisibility()
	{
		if (_windows.Count == 0 || _exiting)
			return;
		bool anyVisible = _windows.Any(w => w.Visible);
		if (!anyVisible)
			EnterBackgroundIfNeeded();
		else if (_inBackground)
		{
			_inBackground = false;
			var args = new LeavingBackgroundEventArgs();
			_leavingBackground?.Invoke(this, args);
			CoreApplication.RaiseLeavingBackground(args);
		}
	}

	void EnterBackgroundIfNeeded()
	{
		if (_inBackground)
			return;
		_inBackground = true;
		var args = new EnteredBackgroundEventArgs();
		_enteredBackground?.Invoke(this, args);
		CoreApplication.RaiseEnteredBackground(args);
	}

	partial void OnRunStarting()
	{
		BeginRun();
		_signals = SessionEndWatcher.Start(this);
	}

	partial void OnRunEnded()
	{
		_signals?.Dispose();
		_signals = null;
		CoreApplication.RaiseExiting();
		EndRun();
	}

	// The hosted run (the UI test driver) has the same state as Run, minus the signal watcher.
	partial void OnHostedStarting() => BeginRun();

	partial void OnHostedEnded() => EndRun();

	void BeginRun()
	{
		CoreApplication.Reset();
		_inBackground = false;
		_sessionEnded = false;
		_runEnded = false;
		_previousState = ExecutionStateStore.Begin();
	}

	// Records how the run ended, once: a hosted run is exited by the app and again when the host ends it.
	void EndRun()
	{
		if (_runEnded)
			return;
		_runEnded = true;
		_suspendTimer?.Dispose();
		_suspendTimer = null;
		ExecutionStateStore.End(_failure != null
			? ApplicationExecutionState.NotRunning
			: _sessionEnded ? ApplicationExecutionState.Terminated : ApplicationExecutionState.ClosedByUser);
		CoreApplication.Reset();
	}

	/// <summary>
	/// Activates the app from its command line: a lone URI with a scheme is a protocol activation
	/// (<see cref="OnActivated"/>), arguments that all name existing files a file activation
	/// (<see cref="OnFileActivated"/>), each only when the app overrides the handler, anything else a launch
	/// (<see cref="OnLaunched"/>). With a <c>Package.appxmanifest</c> next to the app, only the schemes and file types it
	/// declares count as activations.
	/// </summary>
	partial void ActivateCore(string arguments, ref bool handled)
	{
		handled = true;
		var view = CoreApplication.MainView;
		var command = CommandLineOverride ?? Environment.GetCommandLineArgs().Skip(1).ToArray();
		var previous = _previousState;
		switch (ActivationArguments.Classify(command, LoadManifest(), out var uri, out var files))
		{
			case ActivationKind.Protocol when Overrides("OnActivated"):
			{
				var protocol = new ProtocolActivatedEventArgs(uri!, previous);
				if (RaisesViewActivated)
					view.RaiseActivated(protocol);
				OnActivated(protocol);
				break;
			}
			case ActivationKind.File when Overrides("OnFileActivated"):
			{
				var file = new FileActivatedEventArgs(files!, "open", previous);
				if (RaisesViewActivated)
					view.RaiseActivated(file);
				OnFileActivated(file);
				break;
			}
			default:
			{
				var launch = new LaunchActivatedEventArgs(
					CommandLineOverride != null ? string.Join(" ", CommandLineOverride) : arguments, previous, "App");
				if (RaisesViewActivated)
					view.RaiseActivated(launch);
				OnLaunched(launch);
				break;
			}
		}
	}

	// False for the CoreApplication.Run host, which raises CoreApplicationView.Activated itself, after Load.
	internal virtual bool RaisesViewActivated => true;

	static AppManifest? LoadManifest() => AppManifest.Load(ManifestDirectoryOverride ?? AppContext.BaseDirectory);

	// Protocols and file types come from the manifest when the app has one; either way an app is protocol- or
	// file-activated only when it overrides the handler, otherwise the command line is a plain launch.
	bool Overrides(string method) =>
		GetType().GetMethod(method, global::System.Reflection.BindingFlags.Instance
			| global::System.Reflection.BindingFlags.NonPublic | global::System.Reflection.BindingFlags.Public)
			?.DeclaringType != typeof(Application);

	partial void ActivateHosted(ref bool handled)
	{
		handled = true;
		var launch = new LaunchActivatedEventArgs(string.Empty, _previousState, "App");
		CoreApplication.MainView.RaiseActivated(launch);
		OnLaunched(launch);
	}

	partial void NotifyUnhandledError(Exception exception, bool handled) =>
		CoreApplication.RaiseUnhandledError(exception, handled);
}
