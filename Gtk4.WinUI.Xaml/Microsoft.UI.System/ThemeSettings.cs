using global::Windows.Foundation;
using Microsoft.UI.Xaml;

namespace Microsoft.UI.System;

/// <summary>
/// The theme settings of the desktop for a window. <see cref="HighContrast"/> is on when the GTK theme is one of the
/// HighContrast themes or the interface contrast preference is "more"; <see cref="HighContrastScheme"/> is then the
/// theme name (else empty), the same reading as <c>Windows.UI.ViewManagement.AccessibilitySettings</c>.
/// <see cref="Changed"/> is raised, on the thread GTK signals from, when that reading changes (a switch to or from
/// a HighContrast theme, or between two of them); a change of the GTK theme that leaves the reading as it was does
/// not raise it. All windows share the desktop's settings, so the window id is not used.
/// </summary>
public sealed class ThemeSettings
{
	readonly HighContrastWatch _watch;
	TypedEventHandler<ThemeSettings, object>? _changed;

	ThemeSettings()
	{
		_watch = new HighContrastWatch(() => _changed?.Invoke(this, null!));
	}

	public bool HighContrast => HighContrastState.IsOn;

	public string HighContrastScheme => HighContrastState.Scheme;

	public event TypedEventHandler<ThemeSettings, object> Changed
	{
		add
		{
			lock (_watch)
			{
				var before = _changed;
				_changed += value;
				if (!ReferenceEquals(before, _changed))
					_watch.Added();
			}
		}
		remove
		{
			lock (_watch)
			{
				var before = _changed;
				_changed -= value;
				if (!ReferenceEquals(before, _changed))
					_watch.Removed();
			}
		}
	}

	/// <summary>Creates the settings for <paramref name="windowId"/>; every window reads the desktop's settings.</summary>
	public static ThemeSettings CreateForWindowId(WindowId windowId) => new ThemeSettings();
}
