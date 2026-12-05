using System;

namespace Microsoft.UI.Xaml;

/// <summary>The high-contrast setting of the desktop, read from the GTK settings.</summary>
interface IHighContrastSource
{
	/// <summary>The scheme name when high contrast is on, else an empty string.</summary>
	string Scheme();

	/// <summary>Calls <paramref name="changed"/> when the setting may have changed.</summary>
	IDisposable Watch(Action changed);
}

/// <summary>
/// High contrast is on when the GTK theme name contains "HighContrast" (the GNOME themes HighContrast and
/// HighContrastInverse) or the interface contrast preference (<c>gtk-interface-contrast</c>, GTK 4.20 and later) is
/// "more". The scheme name is the theme name, else "More contrast".
/// </summary>
sealed class GtkHighContrastSource : IHighContrastSource
{
	public string Scheme()
	{
		try
		{
			if (Gdk.Display.Default == null)
				return string.Empty;
			var settings = Gtk.Settings.Default;
			var theme = settings.GtkThemeName ?? string.Empty;
			if (theme.IndexOf("HighContrast", StringComparison.OrdinalIgnoreCase) >= 0)
				return theme;
			try
			{
				if (settings.GtkInterfaceContrast == Gtk.InterfaceContrast.More)
					return "More contrast";
			}
			catch (Exception)
			{
				// Before GTK 4.20 there is no contrast setting.
			}
		}
		catch (Exception)
		{
			// No GTK runtime or display: high contrast is off.
		}
		return string.Empty;
	}

	public IDisposable Watch(Action changed)
	{
		try
		{
			if (Gdk.Display.Default != null)
			{
				var settings = Gtk.Settings.Default;
				GLib.NotifyHandler handler = (o, e) => changed();
				settings.AddNotification("gtk-theme-name", handler);
				bool contrast = false;
				try
				{
					settings.AddNotification("gtk-interface-contrast", handler);
					contrast = true;
				}
				catch (Exception)
				{
					// Before GTK 4.20 there is no contrast setting.
				}
				return new Subscription(() =>
				{
					settings.RemoveNotification("gtk-theme-name", handler);
					if (contrast)
						settings.RemoveNotification("gtk-interface-contrast", handler);
				});
			}
		}
		catch (Exception)
		{
			// No GTK: nothing changes.
		}
		return new Subscription(() => { });
	}

	sealed class Subscription : IDisposable
	{
		readonly Action _dispose;

		public Subscription(Action dispose)
		{
			_dispose = dispose;
		}

		public void Dispose()
		{
			try { _dispose(); }
			catch (Exception) { }
		}
	}
}

/// <summary>The shared high-contrast reading of <c>ThemeSettings</c> and <c>AccessibilitySettings</c>; replaceable in tests.</summary>
static class HighContrastState
{
	public static IHighContrastSource Source { get; set; } = new GtkHighContrastSource();

	public static string Scheme => Source.Scheme();

	public static bool IsOn => Scheme.Length > 0;
}

/// <summary>Raises an event when the high-contrast reading changes, for as long as there are handlers.</summary>
sealed class HighContrastWatch
{
	readonly object _gate = new object();
	readonly Action _raise;
	int _handlers;
	string _last = string.Empty;
	IDisposable? _subscription;

	public HighContrastWatch(Action raise)
	{
		_raise = raise;
	}

	public void Added()
	{
		lock (_gate)
		{
			if (_handlers++ > 0)
				return;
			_last = HighContrastState.Scheme;
			_subscription = HighContrastState.Source.Watch(Check);
		}
	}

	public void Removed()
	{
		lock (_gate)
		{
			if (_handlers == 0 || --_handlers > 0)
				return;
			_subscription?.Dispose();
			_subscription = null;
		}
	}

	void Check()
	{
		lock (_gate)
		{
			var now = HighContrastState.Scheme;
			if (now == _last)
				return;
			_last = now;
		}
		_raise();
	}
}
