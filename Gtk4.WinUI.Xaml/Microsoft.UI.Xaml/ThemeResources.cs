using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Theme bookkeeping: the theme a lookup is made for, and the live windows, through which an application theme change
/// reaches the element trees. A {ThemeResource} is re-evaluated by generated code in an ActualThemeChanged handler, and
/// that handler runs with the element's theme as the ambient lookup theme, so a ResourceDictionary lookup picks the right
/// theme dictionary.
/// </summary>
static class ThemeResources
{
	[ThreadStatic]
	static ElementTheme? _ambient;

	static readonly List<WeakReference<Window>> _windows = new List<WeakReference<Window>>();

	public static ElementTheme AppTheme =>
		Application.Current?.RequestedTheme == ApplicationTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;

	/// <summary>The theme dictionary lookups use: the ambient element theme, else the application theme.</summary>
	public static ElementTheme LookupTheme => _ambient ?? AppTheme;

	/// <summary>Runs <paramref name="action"/> with lookups made for <paramref name="theme"/>.</summary>
	public static void WithTheme(ElementTheme theme, Action action)
	{
		var previous = _ambient;
		_ambient = theme;
		try { action(); }
		finally { _ambient = previous; }
	}

	/// <summary>The primary text brush of <paramref name="theme"/> as a WPF brush (Light for Default).</summary>
	public static global::System.Windows.Media.Brush? TextBrush(ElementTheme theme) =>
		FluentResources.TryGet("TextFillColorPrimaryBrush", theme, out var brush) ? ((Media.Brush)brush).ToWpf() : null;

	public static void Observe(Window window)
	{
		lock (_windows)
		{
			_windows.RemoveAll(w => !w.TryGetTarget(out _));
			foreach (var weak in _windows)
				if (weak.TryGetTarget(out var existing) && ReferenceEquals(existing, window))
					return;
			_windows.Add(new WeakReference<Window>(window));
		}
	}

	/// <summary>Stops theme-refreshing a closed window that is not collected yet.</summary>
	public static void Forget(Window window)
	{
		lock (_windows)
			_windows.RemoveAll(w => !w.TryGetTarget(out var existing) || ReferenceEquals(existing, window));
	}

	/// <summary>Drops every observed window (the application that owned them has ended).</summary>
	public static void ForgetAll()
	{
		lock (_windows)
			_windows.Clear();
	}

	/// <summary>Raised after an application theme change reached the windows (the UWP UISettings follow it).</summary>
	public static event Action? ApplicationThemeChanged;

	/// <summary>Tells every live window the application theme changed: it restyles and refreshes its content tree.</summary>
	public static void NotifyApplicationThemeChanged()
	{
		var alive = new List<Window>();
		lock (_windows)
		{
			_windows.RemoveAll(w => !w.TryGetTarget(out _));
			foreach (var weak in _windows)
				if (weak.TryGetTarget(out var window))
					alive.Add(window);
		}
		foreach (var window in alive)
		{
			window.ApplyThemeBackground();
			window.RefreshContentTheme();
		}
		ApplicationThemeChanged?.Invoke();
	}
}
