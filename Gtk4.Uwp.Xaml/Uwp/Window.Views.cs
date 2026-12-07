using System;
using System.Threading;
using Windows.ApplicationModel.Core;
using Wpf = System.Windows;

namespace Windows.UI.Xaml;

// The views of the app (CoreApplication): which window Window.Current answers with while the layer runs several
// views on its one UI thread.
public sealed partial class Window
{
	// The window of the view whose dispatcher callback is running; null outside one.
	[ThreadStatic]
	static Window? _scoped;

	// The window of a secondary view the user activated last; null while the main view is the foreground one.
	[ThreadStatic]
	static Window? _foreground;

	/// <summary>The view this window is the window of; null until the view asks for the main window.</summary>
	internal CoreApplicationView? View { get; set; }

	internal bool IsClosed => _closed;

	/// <summary>The view whose callback is running (secondary views only).</summary>
	internal static CoreApplicationView? ScopedView => _scoped?._closed == false ? _scoped.View : null;

	/// <summary>The identifier of this window's view: the <c>ApplicationView.Id</c> and the id of <c>ApplicationViewSwitcher</c>.</summary>
	internal int ViewId
	{
		get
		{
			if (View == null)
				CoreApplication.GetCurrentView();
			return (View ?? CoreApplication.MainView).Id;
		}
	}

	/// <summary>Creates the (hidden) window of a secondary view.</summary>
	internal static Window CreateForView(CoreApplicationView view) => new Window(view);

	/// <summary>
	/// Makes <see cref="Current"/> answer with this window until the scope is disposed, and installs a
	/// synchronization context so that the continuations of an <c>await</c> inside the scope run in it too.
	/// </summary>
	internal IDisposable EnterScope() => new ViewScope(this);

	// A window of a secondary view becomes the one Current answers with when the user activates it; activating the
	// main window gives the answer back to it.
	internal void BecomeForeground() => _foreground = View is { IsMain: false } ? this : null;

	sealed class ViewScope : IDisposable
	{
		readonly Window? _previousScope;
		readonly SynchronizationContext? _previousContext;
		readonly bool _restoreContext;

		public ViewScope(Window window)
		{
			_previousScope = _scoped;
			_scoped = window;
			_previousContext = SynchronizationContext.Current;
			if (!(_previousContext is ViewSynchronizationContext existing && ReferenceEquals(existing.Window, window)))
			{
				SynchronizationContext.SetSynchronizationContext(new ViewSynchronizationContext(window, _previousContext, Wpf.Threading.Dispatcher.CurrentDispatcher));
				_restoreContext = true;
			}
		}

		public void Dispose()
		{
			_scoped = _previousScope;
			if (_restoreContext)
				SynchronizationContext.SetSynchronizationContext(_previousContext);
		}
	}

	/// <summary>Runs posted continuations on the UI thread inside the scope of a window.</summary>
	sealed class ViewSynchronizationContext : SynchronizationContext
	{
		readonly SynchronizationContext? _inner;
		readonly Wpf.Threading.Dispatcher _ui;

		public ViewSynchronizationContext(Window window, SynchronizationContext? inner, Wpf.Threading.Dispatcher ui)
		{
			Window = window;
			_inner = inner;
			_ui = ui;
		}

		public Window Window { get; }

		public override void Post(SendOrPostCallback d, object? state)
		{
			void Run(object? s)
			{
				using (Window.EnterScope())
					d(s);
			}
			if (_inner != null)
				_inner.Post(Run, state);
			else
				_ui.BeginInvoke(new Action(() => Run(state)));
		}

		public override void Send(SendOrPostCallback d, object? state)
		{
			using (Window.EnterScope())
				d(state);
		}

		public override SynchronizationContext CreateCopy() => new ViewSynchronizationContext(Window, _inner, _ui);
	}
}
