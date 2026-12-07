using System;
using System.Collections.Generic;
using Microsoft.UI.Dispatching;

namespace Microsoft.UI.Xaml;

public partial class Application
{
	/// <summary>
	/// Test seam (the UI test driver): starts the application the way <see cref="Start"/> does, on the calling
	/// thread, but returns instead of running the loop; the caller iterates the GLib loop. <c>OnLaunched</c> is posted
	/// and runs on the first iteration. <see cref="EndHosted"/> undoes it.
	/// </summary>
	internal static Application StartHosted(Func<Application> create)
	{
		if (create == null) throw new ArgumentNullException(nameof(create));
		if (_started)
			throw new InvalidOperationException("The application is already started.");
		_started = true;
		try
		{
			global::System.Windows.Application.InitGtk();
			var dispatcher = global::System.Windows.Threading.Dispatcher.CurrentDispatcher;
			dispatcher.UnhandledException += OnDispatcherUnhandled;
			DispatcherQueue.CreateForCurrentThread();
			var app = create();
			if (!ReferenceEquals(app, _current))
				throw new InvalidOperationException("The factory did not create the Application.");
			app.OnHostedStarting();
			dispatcher.BeginInvoke(() => app.Guard(app.LaunchHosted));
			return app;
		}
		catch
		{
			ResetHosted();
			throw;
		}
	}

	void LaunchHosted()
	{
		bool handled = false;
		ActivateHosted(ref handled);
		if (!handled)
			OnLaunched(new LaunchActivatedEventArgs(string.Empty));
	}

	// The UWP layer activates through the same lifecycle as Run (previous execution state, view activation).
	partial void ActivateHosted(ref bool handled);

	// The UWP layer starts and ends a run's state (execution state marker, core application) as Run does.
	partial void OnHostedStarting();

	partial void OnHostedEnded();

	/// <summary>The windows the application has shown, in order.</summary>
	internal IReadOnlyList<Window> HostedWindows => _windows;

	/// <summary>The exception that ended the application's launch or a callback, if any.</summary>
	internal Exception? HostedFailure => _failure;

	/// <summary>Closes the windows and releases the process-wide state <see cref="StartHosted"/> took.</summary>
	internal void EndHosted()
	{
		try
		{
			Exit();
			OnHostedEnded();
		}
		finally
		{
			ResetHosted();
		}
	}

	static void ResetHosted()
	{
		try
		{
			global::System.Windows.Threading.Dispatcher.CurrentDispatcher.UnhandledException -= OnDispatcherUnhandled;
		}
		finally
		{
			ResetResourceManagerRequest();
			_current = null;
			_started = false;
			DispatcherQueue.ResetCurrentThread();
		}
	}
}
