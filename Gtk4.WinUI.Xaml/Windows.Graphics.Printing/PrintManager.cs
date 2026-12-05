using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using global::Windows.Foundation;
using Gtk4.WinUI.Platform;

namespace Windows.Graphics.Printing;

/// <summary>
/// Starts print jobs. <see cref="ShowPrintUIAsync()"/> raises <see cref="PrintTaskRequested"/>, runs the print source
/// the app set (a <c>PrintDocument.DocumentSource</c>), opens the GTK print dialog, and prints the pages through
/// <c>Gtk.PrintOperation</c>. The job runs on the calling (UI) thread and the returned operation is complete when it
/// returns: true when the dialog was shown (also when the user cancelled it), false when the app created no task.
/// The task reports <c>Submitting</c>, <c>Progressing</c> and <c>Completed</c> (Submitted, Canceled, or Failed when the
/// source is not a <c>PrintDocument</c> or the job failed). A page is printed as the raster of its element.
/// </summary>
public sealed class PrintManager
{
	static readonly object _gate = new object();
	static readonly Dictionary<ulong, PrintManager> _byWindow = new Dictionary<ulong, PrintManager>();
	static PrintManager? _current;

	readonly ulong _window;

	PrintManager(ulong window)
	{
		_window = window;
	}

	public event TypedEventHandler<PrintManager, PrintTaskRequestedEventArgs>? PrintTaskRequested;

	/// <summary>True: GTK's print support is part of the GTK runtime.</summary>
	public static bool IsSupported() => true;

	public static PrintManager GetForCurrentView()
	{
		lock (_gate)
			return _current ??= new PrintManager(0);
	}

	public static IAsyncOperation<bool> ShowPrintUIAsync() => GetForCurrentView().Show();

	internal static PrintManager ForWindow(IntPtr window)
	{
		ulong key = unchecked((ulong)window.ToInt64());
		lock (_gate)
		{
			if (!_byWindow.TryGetValue(key, out var manager))
				_byWindow[key] = manager = new PrintManager(key);
			return manager;
		}
	}

	internal IAsyncOperation<bool> Show()
	{
		try
		{
			return Async.FromTask(Task.FromResult(PrintJob.Run(this, _window, Raise)));
		}
		catch (Exception ex)
		{
			return Async.FromTask(Task.FromException<bool>(ex));
		}
	}

	void Raise(PrintTaskRequestedEventArgs args) => PrintTaskRequested?.Invoke(this, args);
}

/// <summary>The window-based entry points of <see cref="PrintManager"/> (what <c>IPrintManagerInterop</c> offers).</summary>
public static class PrintManagerInterop
{
	public static PrintManager GetForWindow(IntPtr appWindow) => PrintManager.ForWindow(appWindow);

	public static IAsyncOperation<bool> ShowPrintUIForWindowAsync(IntPtr appWindow) =>
		PrintManager.ForWindow(appWindow).Show();
}
