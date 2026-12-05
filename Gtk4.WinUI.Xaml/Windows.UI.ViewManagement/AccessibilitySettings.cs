using System;
using Microsoft.UI.Xaml;
using Windows.Foundation;

namespace Windows.UI.ViewManagement;

/// <summary>
/// The accessibility settings of the desktop. <see cref="HighContrast"/> is on when the GTK theme is one of the
/// HighContrast themes or the interface contrast preference is "more"; <see cref="HighContrastScheme"/> is then the
/// theme name (else empty). <see cref="HighContrastChanged"/> is raised, on the thread GTK signals from, when that
/// reading changes.
/// </summary>
public sealed class AccessibilitySettings
{
	readonly HighContrastWatch _watch;
	TypedEventHandler<AccessibilitySettings, object>? _changed;

	public AccessibilitySettings()
	{
		_watch = new HighContrastWatch(() => _changed?.Invoke(this, null!));
	}

	public bool HighContrast => Microsoft.UI.Xaml.HighContrastState.IsOn;

	public string HighContrastScheme => Microsoft.UI.Xaml.HighContrastState.Scheme;

	public event TypedEventHandler<AccessibilitySettings, object> HighContrastChanged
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
}
