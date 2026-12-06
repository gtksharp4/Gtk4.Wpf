using System;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Microsoft.Win32;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>Opens a URI, file or folder in the user's default application.</summary>
interface ILaunchBackend
{
	Task<bool> LaunchUriAsync(Uri uri);

	Task<bool> LaunchFileAsync(string path);

	Task<bool> LaunchFolderAsync(string path);
}

/// <summary>
/// The operating system calls behind the platform APIs. Each is replaceable, so that tests drive the API
/// surface through fakes and never open a dialog, launch a browser or touch the user's clipboard.
/// </summary>
static class PlatformServices
{
	static IFileDialogPresenter? _fileDialogs;
	static ILaunchBackend? _launcher;

	public static IFileDialogPresenter FileDialogs
	{
		get => _fileDialogs ??= new GtkFileDialogPresenter();
		set => _fileDialogs = value;
	}

	public static ILaunchBackend Launcher
	{
		get => _launcher ??= new GtkLaunchBackend();
		set => _launcher = value;
	}

	/// <summary>Maps the window handle given to a picker to the window that should own the dialog, or null.</summary>
	public static Func<ulong, Wpf.Window?> WindowResolver { get; set; } = _ => null;
}

/// <summary>Runs work on the GTK thread, which owns every dialog and launcher.</summary>
static class UiThread
{
	static Wpf.Threading.Dispatcher? _ui;

	public static Task<T> Run<T>(Func<T> work)
	{
		// A thread with a DispatcherQueue is the UI thread: remember its dispatcher for callers on other threads.
		if (DispatcherQueue.GetForCurrentThread() != null)
			_ui = Wpf.Threading.Dispatcher.CurrentDispatcher;
		var dispatcher = _ui;
		if (dispatcher == null || dispatcher.CheckAccess())
			return Invoke(work);
		var completion = new TaskCompletionSource<T>();
		dispatcher.BeginInvoke(new Action(() =>
		{
			try { completion.SetResult(work()); }
			catch (Exception e) { completion.SetException(e); }
		}));
		return completion.Task;
	}

	public static async Task<T> RunAsync<T>(Func<Task<T>> work) => await await Run(work);

	static Task<T> Invoke<T>(Func<T> work)
	{
		try { return Task.FromResult(work()); }
		catch (Exception e) { return Task.FromException<T>(e); }
	}
}

/// <summary>Launches through <c>Gtk.UriLauncher</c> and <c>Gtk.FileLauncher</c>. Needs a display; no test runs it.</summary>
sealed class GtkLaunchBackend : ILaunchBackend
{
	static readonly global::System.Collections.Generic.HashSet<object> _pending =
		new global::System.Collections.Generic.HashSet<object>();

	public Task<bool> LaunchUriAsync(Uri uri) => UiThread.RunAsync(() =>
	{
		var completion = new TaskCompletionSource<bool>();
		var launcher = new Gtk.UriLauncher(uri.AbsoluteUri);
		Start(completion, done => launcher.Launch(null, null!, done), result => launcher.LaunchFinish(result));
		return completion.Task;
	});

	public Task<bool> LaunchFileAsync(string path) => UiThread.RunAsync(() => LaunchPath(path));

	public Task<bool> LaunchFolderAsync(string path) => UiThread.RunAsync(() => LaunchPath(path));

	static Task<bool> LaunchPath(string path)
	{
		var completion = new TaskCompletionSource<bool>();
		var launcher = new Gtk.FileLauncher(GLib.FileFactory.NewForPath(path));
		Start(completion, done => launcher.Launch(null, null!, done), result => launcher.LaunchFinish(result));
		return completion.Task;
	}

	static void Start(
		TaskCompletionSource<bool> completion, Action<GLib.AsyncReadyCallback> begin, Func<GLib.IAsyncResult, bool> finish)
	{
		GLib.AsyncReadyCallback? done = null;
		done = (source, result, data) =>
		{
			lock (_pending)
				_pending.Remove(done!);
			try { completion.TrySetResult(finish(result)); }
			catch (GLib.GException) { completion.TrySetResult(false); }
		};
		lock (_pending)
			_pending.Add(done);
		begin(done);
	}
}
