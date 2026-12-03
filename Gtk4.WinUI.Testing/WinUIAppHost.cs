using System;
using System.Linq;
using System.Reflection;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using Gtk4.Wpf.Testing;
using Microsoft.UI.Xaml;

namespace Gtk4.WinUI.Testing;

/// <summary>
/// An unmodified WinUI 3 application running in the test process on the GTK thread, exposed through UI
/// Automation. The application starts the way <c>Application.Start</c> starts it (a new <c>Application</c>, then
/// <c>OnLaunched</c>), but the test process iterates the loop. Every member may be called from the test thread;
/// calls marshal to the GTK thread.
/// </summary>
public sealed partial class WinUIAppHost : IDisposable
{
	readonly bool _previousNoActivate;
	bool _disposed;

	WinUIAppHost(Application application, Window window, bool previousNoActivate)
	{
		Application = application;
		Window = window;
		_previousNoActivate = previousNoActivate;
		Input = new UiInput(() => window.Peer);
	}

	/// <summary>The running application.</summary>
	public Application Application { get; }

	/// <summary>The main window (the first one the application showed). Touch it only through <see cref="Invoke(Action)"/>.</summary>
	public Window Window { get; }

	/// <summary>Routed keyboard and mouse input, raised through the engine's own input path (no operating-system input).</summary>
	public UiInput Input { get; }

	/// <summary>The main window as a UI Automation element: the default scope of <see cref="Find"/>.</summary>
	public AutomationElement MainWindow => GtkThread.Invoke(() =>
		AutomationElement.Wrap(UIElementAutomationPeer.CreatePeerForElement(Window.Peer)!, null));

	/// <summary>Starts <typeparamref name="TApp"/> (a WinUI <c>Application</c>): its <c>OnLaunched</c> shows the window.</summary>
	public static WinUIAppHost Start<TApp>() where TApp : Application, new() => Start(typeof(TApp));

	/// <summary>Starts an application of <paramref name="applicationType"/> as <c>Application.Start</c> would.</summary>
	public static WinUIAppHost Start(Type applicationType)
	{
		if (applicationType == null) throw new ArgumentNullException(nameof(applicationType));
		return Launch(() => (Application)Activator.CreateInstance(applicationType, nonPublic: true)!,
			$"{applicationType.Name} showed no window: create and Activate one in OnLaunched.");
	}

	/// <summary>Starts a plain <see cref="Application"/> and activates the window the factory returns.</summary>
	public static WinUIAppHost Start(Func<Window> windowFactory)
	{
		if (windowFactory == null) throw new ArgumentNullException(nameof(windowFactory));
		return Launch(() => new HostedApplication(windowFactory), "The window factory showed no window.");
	}

	static WinUIAppHost Launch(Func<Application> create, string noWindowMessage)
	{
		if (GtkThread.UnavailableReason is { } reason)
			throw new InvalidOperationException(reason);
		return GtkThread.Invoke(() =>
		{
			bool previous = Window.DefaultNoActivate;
			Window.DefaultNoActivate = true; // a test run must never take the focus from the user
			Application? app = null;
			try
			{
				app = Application.StartHosted(create);
				Window? window = null;
				bool shown = GtkThread.PumpUntil(() =>
				{
					window = app.HostedWindows.FirstOrDefault();
					return app.HostedFailure != null
						|| (window != null && window.Peer.Widget.IsMapped && window.Peer.Widget.Width > 0);
				}, TimeSpan.FromSeconds(10));
				if (app.HostedFailure is { } failure)
					throw new InvalidOperationException("The application failed while starting: " + failure.Message, failure);
				var host = window == null ? null : new WinUIAppHost(app, window, previous);
				if (!shown || host == null)
					throw new WaitTimeoutException(window == null ? noWindowMessage
						: "The main window was not mapped within 10 s." + Environment.NewLine + "Automation tree:"
						+ Environment.NewLine + DumpWindows(app));
				GtkThread.WaitForIdle();
				return host;
			}
			catch
			{
				Window.DefaultNoActivate = previous;
				app?.EndHosted();
				throw;
			}
		});
	}

	/// <summary>Runs <paramref name="action"/> on the GTK thread, for direct access to WinUI objects.</summary>
	public void Invoke(Action action) => GtkThread.Invoke(action);

	/// <summary>Runs <paramref name="func"/> on the GTK thread and returns its value.</summary>
	public T Invoke<T>(Func<T> func) => GtkThread.Invoke(func);

	/// <summary>Finds the first descendant of the main window matching <paramref name="by"/>, or throws.</summary>
	public AutomationElement Find(By by) => MainWindow.Find(by);

	/// <summary>Finds the first descendant of the main window matching <paramref name="by"/>, or <c>null</c>.</summary>
	public AutomationElement? TryFind(By by) => MainWindow.TryFind(by);

	/// <summary>Finds every descendant of the main window matching <paramref name="by"/>.</summary>
	public AutomationElement[] FindAll(By by) => MainWindow.FindAll(by);

	/// <summary>
	/// The WinUI element behind <paramref name="element"/> as a <typeparamref name="T"/>, for assertions on the
	/// control's own properties. Read its properties through <see cref="Invoke{T}(Func{T})"/>.
	/// </summary>
	public T ElementOf<T>(AutomationElement element) where T : UIElement =>
		By.OwnerOf(element) as T ?? throw new InvalidOperationException(
			$"The automation element is not backed by a {typeof(T).Name}.");


	/// <summary>The automation tree of every window of the application.</summary>
	public string DumpTree() => GtkThread.Invoke(() => DumpWindows(Application));

	static string DumpWindows(Application app) => string.Concat(app.HostedWindows.Select(w =>
		TreeDump.Of(AutomationElement.Wrap(UIElementAutomationPeer.CreatePeerForElement(w.Peer)!, null))));

	/// <summary>Closes every window and detaches the automation subscriptions.</summary>
	public void Dispose()
	{
		if (_disposed) return;
		_disposed = true;
		GtkThread.Invoke(() =>
		{
			System.Windows.Automation.Automation.RemoveAllEventHandlers();
			try
			{
				Application.EndHosted();
				try { GtkThread.WaitForIdle(TimeSpan.FromSeconds(2)); }
				catch (WaitTimeoutException) { } // a busy app must not block teardown
			}
			finally { Window.DefaultNoActivate = _previousNoActivate; }
		});
	}

	sealed class HostedApplication : Application
	{
		readonly Func<Window> _factory;

		internal HostedApplication(Func<Window> factory) => _factory = factory;

		protected override void OnLaunched(LaunchActivatedEventArgs args) => _factory().Activate();
	}
}
