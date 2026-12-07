using System;
using System.Collections.Generic;
using System.Linq;
using Windows.ApplicationModel.Activation;
using Windows.Foundation.Collections;
using Wpf = System.Windows;
using WpfThreading = System.Windows.Threading;

namespace Windows.ApplicationModel.Core;

public sealed class UnhandledError
{
	readonly Exception _exception;

	internal UnhandledError(Exception exception, bool handled)
	{
		_exception = exception;
		Handled = handled;
	}

	/// <summary>True when <c>Application.UnhandledException</c> handled the error.</summary>
	public bool Handled { get; }

	/// <summary>Rethrows the error when nothing handled it, which ends the app as an unhandled exception does.</summary>
	public void Propagate()
	{
		if (!Handled)
			global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(_exception).Throw();
	}
}

public sealed class UnhandledErrorDetectedEventArgs
{
	internal UnhandledErrorDetectedEventArgs(UnhandledError error)
	{
		UnhandledError = error;
	}

	public UnhandledError UnhandledError { get; }
}

/// <summary>
/// The app and its views. The layer has one process and one UI thread, so every view runs on that thread (see
/// <see cref="CoreApplicationView"/>), and the process lifecycle is the one <c>Windows.UI.Xaml.Application</c> drives:
/// <see cref="Suspending"/> when the last window closes or the session ends, <see cref="Exiting"/> when the loop ends,
/// <see cref="Resuming"/> and <see cref="BackgroundActivated"/> never (nothing suspends the process, and there is no
/// background task host).
/// </summary>
public static class CoreApplication
{
	static readonly object _gate = new object();
	static readonly List<CoreApplicationView> _views = new List<CoreApplicationView>();
	static readonly IPropertySet _properties = new PropertySet();
	static CoreApplicationView? _main;
	static int _lastId;
	static EventHandler<object>? _resuming;
	static EventHandler<BackgroundActivatedEventArgs>? _backgroundActivated;

	/// <summary>The application id of the manifest entry; the layer's apps have the one entry <c>App</c>.</summary>
	public static string Id => "App";

	public static IPropertySet Properties => _properties;

	public static event EventHandler<SuspendingEventArgs>? Suspending;

	/// <summary>Never raised: nothing suspends the process, so there is nothing to resume from.</summary>
	public static event EventHandler<object>? Resuming
	{
		add => _resuming += value;
		remove => _resuming -= value;
	}

	public static event EventHandler<EnteredBackgroundEventArgs>? EnteredBackground;

	public static event EventHandler<LeavingBackgroundEventArgs>? LeavingBackground;

	/// <summary>Never raised: the layer has no background task host.</summary>
	public static event EventHandler<BackgroundActivatedEventArgs>? BackgroundActivated
	{
		add => _backgroundActivated += value;
		remove => _backgroundActivated -= value;
	}

	/// <summary>Raised when the event loop ends, after <see cref="Suspending"/> if the app was suspended.</summary>
	public static event EventHandler<object>? Exiting;

	public static event EventHandler<UnhandledErrorDetectedEventArgs>? UnhandledErrorDetected;

	/// <summary>
	/// The first view, whose window is <c>Window.Current</c> of the UI thread. Created at first use on the UI thread;
	/// from another thread it is only available once the UI thread has asked for it (the app start does).
	/// </summary>
	public static CoreApplicationView MainView
	{
		get
		{
			lock (_gate)
			{
				if (_main != null && !_main.IsClosed)
					return _main;
				var current = Windows.UI.Xaml.Window.Main;
				if (current == null)
				{
					if (_main != null)
						return _main;
					throw new InvalidOperationException("The main view is created on the UI thread.");
				}
				var main = current.View;
				if (main == null)
				{
					main = new CoreApplicationView(++_lastId, true);
					main.Window = current;
				}
				_views.RemoveAll(v => v.IsMain || v.IsClosed);
				_views.Insert(0, main);
				return _main = main;
			}
		}
	}

	/// <summary>The open views: the main view first, then the ones of <c>CreateNewView</c> in creation order.</summary>
	public static IReadOnlyList<CoreApplicationView> Views
	{
		get
		{
			var main = MainView;
			lock (_gate)
			{
				_views.RemoveAll(v => v.IsClosed);
				return _views.ToArray();
			}
		}
	}

	/// <summary>The view of the calling code: the view whose callback runs, else the main view.</summary>
	public static CoreApplicationView GetCurrentView()
	{
		var current = Windows.UI.Xaml.Window.Current;
		return current?.View ?? MainView;
	}

	/// <summary>
	/// Creates a view with an empty window of its own. It runs on the UI thread (UWP gives a view a thread of its
	/// own): its <see cref="CoreApplicationView.Dispatcher"/> callbacks see their view as <c>Window.Current</c>. The
	/// window stays hidden until <c>Window.Activate</c> or <c>ApplicationViewSwitcher.TryShowAsStandaloneAsync</c>.
	/// </summary>
	public static CoreApplicationView CreateNewView()
	{
		var ui = WpfThreading.Dispatcher.Host;
		if (ui != null && !ReferenceEquals(ui, WpfThreading.Dispatcher.CurrentDispatcher))
			return ui.Invoke(CreateNewViewCore);
		return CreateNewViewCore();
	}

	static CoreApplicationView CreateNewViewCore()
	{
		var main = MainView;
		lock (_gate)
		{
			var view = new CoreApplicationView(++_lastId, false);
			_ = view.Window;
			_views.Add(view);
			return view;
		}
	}

	/// <summary>
	/// Runs an app that has no XAML application, only a <c>CoreWindow</c>: starts the loop on the calling thread and
	/// calls the provider's Initialize, SetWindow, Load, Run and Uninitialize in turn. Returns when the provider's
	/// <c>Run</c> returns (the app then ends) or the loop ends.
	/// </summary>
	public static void Run(IFrameworkViewSource viewSource)
	{
		if (viewSource == null)
			throw new ArgumentNullException(nameof(viewSource));
		Windows.UI.Xaml.Application.Start(_ => new FrameworkViewApplication(viewSource));
	}

	/// <summary>Ends the app without raising <see cref="Suspending"/>, as <c>Application.Exit</c>.</summary>
	public static void Exit() => Windows.UI.Xaml.Application.Current?.Exit();

	/// <summary>Not tracked: the layer does not keep apps alive for a use count.</summary>
	public static void EnablePrelaunch(bool value)
	{
	}

	internal static CoreApplicationView? FindView(int id)
	{
		lock (_gate)
			return _views.FirstOrDefault(v => v.Id == id && !v.IsClosed);
	}

	/// <summary>Forgets the views (a new app starts with its own).</summary>
	internal static void Reset()
	{
		lock (_gate)
		{
			_views.Clear();
			_main = null;
		}
		_properties.Clear();
	}

	internal static bool HasSuspendingHandlers => Suspending != null;

	internal static void RaiseSuspending(SuspendingEventArgs args) => Suspending?.Invoke(null, args);

	internal static void RaiseExiting() => Exiting?.Invoke(null, new object());

	internal static void RaiseEnteredBackground(EnteredBackgroundEventArgs args) => EnteredBackground?.Invoke(null, args);

	internal static void RaiseLeavingBackground(LeavingBackgroundEventArgs args) => LeavingBackground?.Invoke(null, args);

	internal static void RaiseUnhandledError(Exception exception, bool handled) =>
		UnhandledErrorDetected?.Invoke(null, new UnhandledErrorDetectedEventArgs(new UnhandledError(exception, handled)));
}
