using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Theme bookkeeping: the theme a lookup is made for, and the observers of the application theme. A
/// {ThemeResource} is re-evaluated by generated code in an ActualThemeChanged handler, and that handler runs with the
/// element's theme as the ambient lookup theme, so a ResourceDictionary lookup picks the right theme dictionary.
/// </summary>
static class ThemeResources
{
	[ThreadStatic]
	static ElementTheme? _ambient;

	static readonly List<WeakReference<FrameworkElement>> _elements = new List<WeakReference<FrameworkElement>>();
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

	/// <summary>An element that restyles with the theme (a subscriber of ActualThemeChanged, or default-coloured).</summary>
	public static void Observe(FrameworkElement element) => Add(_elements, element);

	public static void Observe(Window window) => Add(_windows, window);

	static void Add<T>(List<WeakReference<T>> list, T item) where T : class
	{
		lock (list)
		{
			foreach (var weak in list)
				if (weak.TryGetTarget(out var existing) && ReferenceEquals(existing, item))
					return;
			list.Add(new WeakReference<T>(item));
		}
	}

	static List<T> Alive<T>(List<WeakReference<T>> list) where T : class
	{
		lock (list)
		{
			list.RemoveAll(w => !w.TryGetTarget(out _));
			var alive = new List<T>(list.Count);
			foreach (var weak in list)
				if (weak.TryGetTarget(out var item))
					alive.Add(item);
			return alive;
		}
	}

	/// <summary>Tells every live observer the application theme changed.</summary>
	public static void NotifyApplicationThemeChanged()
	{
		foreach (var window in Alive(_windows))
			window.ApplyThemeBackground();
		foreach (var element in Alive(_elements))
			element.RefreshActualTheme();
	}
}
