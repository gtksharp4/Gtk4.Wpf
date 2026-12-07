using System;
using Windows.Foundation;
using Windows.UI.Xaml;

namespace Windows.UI.ViewManagement;

public enum UIColorType
{
	Background = 0,
	Foreground = 1,
	AccentDark3 = 2,
	AccentDark2 = 3,
	AccentDark1 = 4,
	Accent = 5,
	AccentLight1 = 6,
	AccentLight2 = 7,
	AccentLight3 = 8,
	Complement = 9,
}

public enum UIElementType
{
	ActiveCaption = 0,
	Background = 1,
	ButtonFace = 2,
	ButtonText = 3,
	CaptionText = 4,
	GrayText = 5,
	Highlight = 6,
	HighlightText = 7,
	Hotlight = 8,
	InactiveCaption = 9,
	InactiveCaptionText = 10,
	Window = 11,
	WindowText = 12,
	AccentColor = 1000,
	TextHigh = 1001,
	TextMedium = 1002,
	TextLow = 1003,
	TextContrastWithHigh = 1004,
	NonTextHigh = 1005,
	NonTextMediumHigh = 1006,
	NonTextMedium = 1007,
	NonTextMediumLow = 1008,
	NonTextLow = 1009,
	PageBackground = 1010,
	PopupBackground = 1011,
	OverlayOutsidePopup = 1012,
}

/// <summary>
/// The user's interface settings. Background and foreground follow the application theme (light unless the app asks
/// for dark), the accent colours are the Windows default accent palette (GTK has no accent colour to read), and
/// <see cref="ColorValuesChanged"/> is raised when the application theme changes. Animations, caret blink and
/// double-click times come from the GTK settings; <see cref="TextScaleFactor"/> is the GTK text scaling (1.0 when the
/// settings cannot be read). The scroll bar, cursor and hand preference members are not provided.
/// </summary>
public sealed class UISettings
{
	TypedEventHandler<UISettings, object>? _colorValuesChanged;
	Action? _themeSubscription;

	public UISettings()
	{
	}

	public double TextScaleFactor
	{
		get
		{
			try
			{
				// The Xft DPI is 1/1024ths of a dot per inch; 96 is the unscaled value.
				var dpi = Gtk.Settings.Default?.GtkXftDpi ?? 0;
				return dpi > 0 ? Math.Max(1.0, Math.Round(dpi / 1024.0 / 96.0, 2)) : 1.0;
			}
			catch (Exception)
			{
				return 1.0;
			}
		}
	}

	public bool AnimationsEnabled
	{
		get
		{
			try { return Gtk.Settings.Default?.GtkEnableAnimations ?? true; }
			catch (Exception) { return true; }
		}
	}

	public bool AdvancedEffectsEnabled => false;

	public uint CaretBlinkRate
	{
		get
		{
			try
			{
				var s = Gtk.Settings.Default;
				return s != null && s.GtkCursorBlink ? (uint)Math.Max(0, s.GtkCursorBlinkTime / 2) : 0;
			}
			catch (Exception) { return 530; }
		}
	}

	public uint CaretWidth => 1;

	public uint DoubleClickTime
	{
		get
		{
			try { return (uint)Math.Max(0, Gtk.Settings.Default?.GtkDoubleClickTime ?? 500); }
			catch (Exception) { return 500; }
		}
	}

	public uint MessageDuration => 5;

	public uint MouseHoverTime => 400;

	public Color GetColorValue(UIColorType desiredColor)
	{
		bool dark = Dark;
		switch (desiredColor)
		{
			case UIColorType.Background:
				return dark ? Color.FromArgb(255, 0, 0, 0) : Color.FromArgb(255, 255, 255, 255);
			case UIColorType.Foreground:
				return dark ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(255, 0, 0, 0);
			case UIColorType.AccentDark3: return Palette(0, 66, 117);
			case UIColorType.AccentDark2: return Palette(0, 78, 140);
			case UIColorType.AccentDark1: return Palette(0, 90, 158);
			case UIColorType.AccentLight1: return Palette(58, 150, 221);
			case UIColorType.AccentLight2: return Palette(118, 185, 237);
			case UIColorType.AccentLight3: return Palette(167, 216, 255);
			default: // Accent, and Complement, which is not computed here
				return Palette(0, 120, 212);
		}
	}

	public Color UIElementColor(UIElementType desiredElement)
	{
		bool dark = Dark;
		var back = GetColorValue(UIColorType.Background);
		var fore = GetColorValue(UIColorType.Foreground);
		switch (desiredElement)
		{
			case UIElementType.Background:
			case UIElementType.Window:
			case UIElementType.PageBackground:
			case UIElementType.PopupBackground:
				return back;
			case UIElementType.ButtonFace:
				return dark ? Color.FromArgb(255, 51, 51, 51) : Color.FromArgb(255, 240, 240, 240);
			case UIElementType.GrayText:
			case UIElementType.TextLow:
			case UIElementType.NonTextLow:
				return Color.FromArgb(255, 128, 128, 128);
			case UIElementType.Highlight:
			case UIElementType.Hotlight:
			case UIElementType.ActiveCaption:
			case UIElementType.AccentColor:
				return GetColorValue(UIColorType.Accent);
			case UIElementType.HighlightText:
			case UIElementType.TextContrastWithHigh:
				return Color.FromArgb(255, 255, 255, 255);
			case UIElementType.InactiveCaption:
				return dark ? Color.FromArgb(255, 43, 43, 43) : Color.FromArgb(255, 243, 243, 243);
			case UIElementType.InactiveCaptionText:
			case UIElementType.TextMedium:
			case UIElementType.NonTextMedium:
				return dark ? Color.FromArgb(255, 192, 192, 192) : Color.FromArgb(255, 96, 96, 96);
			case UIElementType.OverlayOutsidePopup:
				return Color.FromArgb(128, back.R, back.G, back.B);
			default: // ButtonText, CaptionText, WindowText, TextHigh, NonTextHigh and the in-between greys
				return fore;
		}
	}

	public event TypedEventHandler<UISettings, object> ColorValuesChanged
	{
		add
		{
			if (_colorValuesChanged == null)
			{
				void OnChanged() => _colorValuesChanged?.Invoke(this, null!);
				ThemeResources.ApplicationThemeChanged += OnChanged;
				_themeSubscription = () => ThemeResources.ApplicationThemeChanged -= OnChanged;
			}
			_colorValuesChanged += value;
		}
		remove
		{
			_colorValuesChanged -= value;
			if (_colorValuesChanged == null)
			{
				_themeSubscription?.Invoke();
				_themeSubscription = null;
			}
		}
	}

	// The system-wide events of the real type have nothing to follow here: the settings are read when asked.
	static bool Dark => Application.Current?.RequestedTheme == ApplicationTheme.Dark;

	static Color Palette(byte r, byte g, byte b) => Color.FromArgb(255, r, g, b);
}
