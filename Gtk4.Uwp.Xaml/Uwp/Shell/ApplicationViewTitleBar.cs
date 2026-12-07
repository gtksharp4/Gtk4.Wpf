using Windows.UI.Xaml;

namespace Windows.UI.ViewManagement;

/// <summary>
/// The title bar colours of a view. The window's GTK header bar takes the background and foreground (active and
/// inactive) and the caption button backgrounds; the foreground of a caption button is a fixed glyph image and is
/// stored only. A colour of null is the default. While the view extends into the title bar the caption buttons draw the button colours.
/// </summary>
public sealed class ApplicationViewTitleBar
{
	readonly Window _window;
	Color? _background, _foreground, _inactiveBackground, _inactiveForeground;
	Color? _buttonBackground, _buttonForeground, _buttonHoverBackground, _buttonHoverForeground;
	Color? _buttonPressedBackground, _buttonPressedForeground, _buttonInactiveBackground, _buttonInactiveForeground;

	internal ApplicationViewTitleBar(Window window)
	{
		_window = window;
	}

	public Color? BackgroundColor { get => _background; set => Set(ref _background, value); }

	public Color? ForegroundColor { get => _foreground; set => Set(ref _foreground, value); }

	public Color? InactiveBackgroundColor { get => _inactiveBackground; set => Set(ref _inactiveBackground, value); }

	public Color? InactiveForegroundColor { get => _inactiveForeground; set => Set(ref _inactiveForeground, value); }

	public Color? ButtonBackgroundColor { get => _buttonBackground; set => Set(ref _buttonBackground, value); }

	public Color? ButtonForegroundColor { get => _buttonForeground; set => Set(ref _buttonForeground, value); }

	public Color? ButtonHoverBackgroundColor
	{
		get => _buttonHoverBackground;
		set => Set(ref _buttonHoverBackground, value);
	}

	public Color? ButtonHoverForegroundColor
	{
		get => _buttonHoverForeground;
		set => Set(ref _buttonHoverForeground, value);
	}

	public Color? ButtonPressedBackgroundColor
	{
		get => _buttonPressedBackground;
		set => Set(ref _buttonPressedBackground, value);
	}

	public Color? ButtonPressedForegroundColor
	{
		get => _buttonPressedForeground;
		set => Set(ref _buttonPressedForeground, value);
	}

	public Color? ButtonInactiveBackgroundColor
	{
		get => _buttonInactiveBackground;
		set => Set(ref _buttonInactiveBackground, value);
	}

	public Color? ButtonInactiveForegroundColor
	{
		get => _buttonInactiveForeground;
		set => Set(ref _buttonInactiveForeground, value);
	}

	void Set(ref Color? field, Color? value)
	{
		field = value;
		_window.ApplyTitleBarColors(this);
	}

	// The CSS for the header bar of one window, scoped by the window's class.
	internal string ToCss(string windowClass)
	{
		var css = new global::System.Text.StringBuilder();
		string bar = "window." + windowClass + " headerbar.wpf-caption";
		Rule(css, bar, "background", _background);
		Rule(css, bar, "color", _foreground);
		Rule(css, bar + " label.wpf-caption-title", "color", _foreground);
		Rule(css, bar + ":backdrop", "background", _inactiveBackground ?? _background);
		Rule(css, bar + ":backdrop label.wpf-caption-title", "color", _inactiveForeground ?? _foreground);
		string button = bar + " windowcontrols button";
		Rule(css, button, "background-color", _buttonBackground);
		Rule(css, button + ":hover", "background-color", _buttonHoverBackground);
		Rule(css, button + ":active", "background-color", _buttonPressedBackground);
		Rule(css, button + ":backdrop", "background-color", _buttonInactiveBackground ?? _buttonBackground);
		return css.ToString();
	}

	static void Rule(global::System.Text.StringBuilder css, string selector, string property, Color? color)
	{
		if (color is not { } c)
			return;
		css.Append(selector).Append(" { ").Append(property).Append(": rgba(").Append(c.R).Append(',').Append(c.G)
			.Append(',').Append(c.B).Append(',').Append((c.A / 255.0).ToString("0.###",
				global::System.Globalization.CultureInfo.InvariantCulture)).Append("); }\n");
	}
}
