using System;
using Windows.UI.Xaml;

namespace Windows.UI.Core;

public enum AppViewBackButtonVisibility
{
	Visible = 0,
	Collapsed = 1,
	Disabled = 2,
}

public sealed class BackRequestedEventArgs
{
	internal BackRequestedEventArgs()
	{
	}

	public bool Handled { get; set; }
}

/// <summary>
/// The system back navigation of a view. <see cref="AppViewBackButtonVisibility"/> shows a back button at the start
/// of the window's header bar (greyed out for <c>Disabled</c>); a click raises <see cref="BackRequested"/>. Hardware
/// back buttons and the Alt+Left shortcut are not wired.
/// </summary>
public sealed class SystemNavigationManager
{
	readonly Window _window;
	AppViewBackButtonVisibility _visibility = AppViewBackButtonVisibility.Collapsed;
	EventHandler<BackRequestedEventArgs>? _backRequested;

	internal SystemNavigationManager(Window window)
	{
		_window = window;
	}

	public static SystemNavigationManager GetForCurrentView() =>
		(Window.Current ?? throw new InvalidOperationException("The calling thread has no view.")).NavigationManager;

	public AppViewBackButtonVisibility AppViewBackButtonVisibility
	{
		get => _visibility;
		set
		{
			_visibility = value;
			_window.ApplyBackButton(value != AppViewBackButtonVisibility.Collapsed,
				value == AppViewBackButtonVisibility.Visible);
		}
	}

	public event EventHandler<BackRequestedEventArgs> BackRequested
	{
		add => _backRequested += value;
		remove => _backRequested -= value;
	}

	internal void RaiseBackRequested() => _backRequested?.Invoke(this, new BackRequestedEventArgs());
}
