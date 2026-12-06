using System;
using global::Windows.UI;

namespace Microsoft.UI.Composition.SystemBackdrops;

/// <summary>
/// What a backdrop controller needs to know about the window it draws for: its theme, whether its input is active
/// and whether high contrast is on. The controllers of the layer read <see cref="IsHighContrast"/> to report
/// <see cref="SystemBackdropState.HighContrast"/>.
/// </summary>
public sealed class SystemBackdropConfiguration
{
	SystemBackdropTheme _theme;
	bool _isInputActive;
	bool _isHighContrast;
	Color? _highContrastBackgroundColor;

	public SystemBackdropConfiguration()
	{
	}

	public SystemBackdropTheme Theme
	{
		get => _theme;
		set
		{
			_theme = value;
			Changed?.Invoke();
		}
	}

	public bool IsInputActive
	{
		get => _isInputActive;
		set
		{
			_isInputActive = value;
			Changed?.Invoke();
		}
	}

	public bool IsHighContrast
	{
		get => _isHighContrast;
		set
		{
			_isHighContrast = value;
			Changed?.Invoke();
		}
	}

	public Color? HighContrastBackgroundColor
	{
		get => _highContrastBackgroundColor;
		set
		{
			_highContrastBackgroundColor = value;
			Changed?.Invoke();
		}
	}

	/// <summary>Raised after any property changes; the controllers re-read their state.</summary>
	internal event Action? Changed;
}
