using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.UI.Dispatching;
using Windows.ApplicationModel.Activation;

namespace Microsoft.UI.Xaml;

public delegate void ApplicationInitializationCallback(ApplicationInitializationCallbackParams p);

public sealed class ApplicationInitializationCallbackParams
{
	internal ApplicationInitializationCallbackParams()
	{
	}
}

public sealed class LaunchActivatedEventArgs
{
	internal LaunchActivatedEventArgs(string arguments)
	{
		Arguments = arguments;
		UWPLaunchActivatedEventArgs = new global::Windows.ApplicationModel.Activation.LaunchActivatedEventArgs(arguments);
	}

	public string Arguments { get; }

	public global::Windows.ApplicationModel.Activation.LaunchActivatedEventArgs UWPLaunchActivatedEventArgs { get; }
}

/// <summary>The application: owns the GLib main loop that <see cref="Start"/> runs on the calling thread.</summary>
public partial class Application
{
	static Application? _current;
	static bool _started;

	readonly List<Window> _windows = new List<Window>();
	ResourceDictionary? _resources;
	ApplicationTheme _requestedTheme = ApplicationTheme.Light;
	GLib.MainLoop? _loop;
	bool _exiting;
	Exception? _failure;
	UnhandledExceptionEventHandler? _unhandled;
	global::Windows.Foundation.TypedEventHandler<object, ResourceManagerRequestedEventArgs>? _resourceManagerRequested;

	public Application()
	{
		if (_current != null)
			throw new InvalidOperationException("Only one Application can exist at a time.");
		_current = this;
	}

	public static Application Current => _current!;

	public ResourceDictionary Resources
	{
		get => _resources ??= new ResourceDictionary { UseFluentFallback = true };
		set
		{
			if (value != null) value.UseFluentFallback = true;
			_resources = value;
		}
	}

	public ApplicationTheme RequestedTheme
	{
		get => _requestedTheme;
		set
		{
			if (_requestedTheme == value) return;
			_requestedTheme = value;
			ThemeResources.NotifyApplicationThemeChanged();
		}
	}

	public DispatcherShutdownMode DispatcherShutdownMode { get; set; } = DispatcherShutdownMode.OnLastWindowClose;

	public event UnhandledExceptionEventHandler UnhandledException
	{
		add => _unhandled += value;
		remove => _unhandled -= value;
	}

	/// <summary>
	/// Raised once, at the first lookup of an app string (x:Uid, ResourceLoader) after a handler was added: the handler
	/// may set <c>CustomResourceManager</c>, which then answers the lookups it has a value for.
	/// </summary>
	public event global::Windows.Foundation.TypedEventHandler<object, ResourceManagerRequestedEventArgs> ResourceManagerRequested
	{
		add
		{
			_resourceManagerRequested += value;
			global::Windows.ApplicationModel.Resources.ResourceStore.ManagerRequest = RequestResourceManager;
		}
		remove
		{
			_resourceManagerRequested -= value;
			if (_resourceManagerRequested == null)
				global::Windows.ApplicationModel.Resources.ResourceStore.ManagerRequest = null;
		}
	}

	/// <summary>
	/// Starts the application on the calling thread, which becomes the UI thread: initialises GTK, creates the
	/// thread's <see cref="DispatcherQueue"/>, runs <paramref name="callback"/> (which creates the application), posts
	/// <see cref="OnLaunched"/> and runs the loop until <see cref="Exit"/> or the last window closes.
	/// </summary>
	public static void Start(ApplicationInitializationCallback callback)
	{
		if (callback == null) throw new ArgumentNullException(nameof(callback));
		if (_started)
			throw new InvalidOperationException("The application is already started.");
		_started = true;
		global::System.Windows.Threading.Dispatcher? dispatcher = null;
		try
		{
			global::System.Windows.Application.InitGtk();
			dispatcher = global::System.Windows.Threading.Dispatcher.CurrentDispatcher;
			dispatcher.UnhandledException += OnDispatcherUnhandled;
			DispatcherQueue.CreateForCurrentThread();
			callback(new ApplicationInitializationCallbackParams());
			var app = _current ?? throw new InvalidOperationException(
				"The initialization callback did not create an Application.");
			app.Run(CommandLineArguments());
		}
		finally
		{
			if (dispatcher != null)
				dispatcher.UnhandledException -= OnDispatcherUnhandled;
			ResetResourceManagerRequest();
			ThemeResources.ForgetAll();
			_current = null;
			_started = false;
			DispatcherQueue.ResetCurrentThread();
		}
	}

	static void OnDispatcherUnhandled(object sender, global::System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
	{
		var app = _current;
		if (app == null)
			return;
		var args = new UnhandledExceptionEventArgs(e.Exception);
		app._unhandled?.Invoke(app, args);
		app.NotifyUnhandledError(e.Exception, args.Handled);
		if (args.Handled)
			e.Handled = true;
	}

	public void Exit()
	{
		if (_exiting)
			return;
		_exiting = true;
		foreach (var window in _windows.ToArray())
			window.Close();
		_loop?.Quit();
	}

	protected virtual void OnLaunched(LaunchActivatedEventArgs args)
	{
	}

	internal void RegisterWindow(Window window) => _windows.Add(window);

	internal void UnregisterWindow(Window window)
	{
		_windows.Remove(window);
		if (_windows.Count == 0 && ShouldExitOnLastWindowClose())
			Exit();
	}

	internal IReadOnlyList<Window> Windows => _windows;

	void Run(string arguments)
	{
		var dispatcher = global::System.Windows.Threading.Dispatcher.CurrentDispatcher;
		OnRunStarting();
		dispatcher.BeginInvoke(() => Guard(() => Launch(arguments)));
		var smoke = SmokeProbe.FromEnvironment(this);
		smoke?.Begin();
		_loop = new GLib.MainLoop();
		_loop.Run();
		smoke?.End();
		_loop = null;
		OnRunEnded();
		if (_failure != null)
			global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(_failure).Throw();
	}

	void Launch(string arguments)
	{
		bool handled = false;
		ActivateCore(arguments, ref handled);
		if (!handled)
			OnLaunched(new LaunchActivatedEventArgs(arguments));
	}

	// The UWP layer (Application.Uwp.cs) decides how the app is activated and reports lifecycle and unhandled errors.
	partial void ActivateCore(string arguments, ref bool handled);

	partial void OnRunStarting();

	partial void OnRunEnded();

	partial void NotifyUnhandledError(Exception exception, bool handled);

	/// <summary>Runs <paramref name="action"/>; an exception goes to UnhandledException, then ends the loop.</summary>
	internal void Guard(Action action)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			var args = new UnhandledExceptionEventArgs(ex);
			_unhandled?.Invoke(this, args);
			NotifyUnhandledError(ex, args.Handled);
			if (args.Handled)
				return;
			_failure = ex;
			_exiting = false;
			Exit();
		}
	}

	static string CommandLineArguments()
	{
		var args = Environment.GetCommandLineArgs();
		return args.Length > 1 ? string.Join(" ", args, 1, args.Length - 1) : string.Empty;
	}
}
