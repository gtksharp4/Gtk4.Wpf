using System;
using System.Threading;
using Windows.ApplicationModel.Activation;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI.Core;
using Windows.UI.Xaml;

namespace Windows.ApplicationModel.Core;

/// <summary>
/// A view of the app: a window with its own dispatcher. The main view is the window of <c>Window.Current</c>; the
/// others come from <see cref="CoreApplication.CreateNewView()"/> and are extra GTK toplevels on the same UI thread.
/// </summary>
public sealed class CoreApplicationView
{
	Window? _window;
	TypedEventHandler<CoreApplicationView, IActivatedEventArgs>? _activated;

	internal CoreApplicationView(int id, bool isMain)
	{
		Id = id;
		IsMain = isMain;
		Dispatcher = isMain
			? CoreDispatcher.ForCurrentThread()
			: new CoreDispatcher(global::System.Windows.Threading.Dispatcher.CurrentDispatcher, this);
	}

	/// <summary>The identifier the view is known by in <c>ApplicationViewSwitcher</c> (the <c>ApplicationView.Id</c>).</summary>
	internal int Id { get; }

	public bool IsMain { get; }

	/// <summary>False: the layer hosts no view inside another process.</summary>
	public bool IsHosted => false;

	/// <summary>False: the layer has no component views.</summary>
	public bool IsComponent => false;

	public CoreDispatcher Dispatcher { get; }

	/// <summary>The dispatcher queue of the UI thread, which every view of the layer shares.</summary>
	public global::Windows.System.DispatcherQueue DispatcherQueue =>
		global::Windows.System.DispatcherQueue.GetForCurrentThread()!;

	public CoreWindow CoreWindow => Window.CoreWindow;

	/// <summary>The title bar of the view (see <see cref="CoreApplicationViewTitleBar"/>).</summary>
	public CoreApplicationViewTitleBar TitleBar => Window.CoreTitleBar;

	/// <summary>Per-view storage for the app; the layer reads nothing from it.</summary>
	public IPropertySet Properties { get; } = new PropertySet();

	public event TypedEventHandler<CoreApplicationView, IActivatedEventArgs> Activated
	{
		add => _activated += value;
		remove => _activated -= value;
	}

	/// <summary>The window of the view, created with a secondary view and adopted for the main one.</summary>
	internal Window Window
	{
		get => _window ??= CreateWindow();
		set
		{
			_window = value;
			value.View = this;
		}
	}

	internal bool IsClosed => _window != null && _window.IsClosed;

	Window CreateWindow() => Window.CreateForView(this);

	internal void RaiseActivated(IActivatedEventArgs args) => _activated?.Invoke(this, args);

	/// <summary>Runs <paramref name="action"/> with <c>Window.Current</c> answering for this view.</summary>
	internal void RunScoped(Action action)
	{
		var window = Window;
		using (window.EnterScope())
			action();
	}
}
