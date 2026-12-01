using System.Linq;

namespace System.Windows.Controls;

public partial class Button
{
	// The GTK button keeps the click, focus and keyboard handling; its own chrome is dropped so only the template
	// draws (the template decides the background, border and size, as in WPF).
	const string TemplatedClass = "wpf-templated";

	static readonly Lazy<Gtk.CssProvider> _templatedChrome = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData($"button.{TemplatedClass} {{ background: none; border: none; box-shadow: none; "
			+ "outline: none; padding: 0; margin: 0; min-height: 0; min-width: 0; border-radius: 0; }");
		return provider;
	});

	bool _chromeProviderAdded;

	internal override bool CanHostTemplateRoot => _button != null;

	// An application's template is drawn; a theme's (Fluent) or the default style's keeps the GTK button look.
	internal override bool ShowsTemplateRoot => Template is { IsThemeTemplate: false } template
		&& !IsDefaultStyleTemplate(template);

	bool IsDefaultStyleTemplate(ControlTemplate template)
	{
		for (var s = Themes.ThemeManager.FindDefaultStyle(DefaultStyleKey as Type ?? GetType()); s != null; s = s.BasedOn)
			if (s.Setters.OfType<Setter>().Any(setter => ReferenceEquals(setter.Value, template)))
				return true;
		return false;
	}

	internal override void AddTemplateWidget(Gtk.Widget widget)
	{
		if (!_chromeProviderAdded)
		{
			_button.StyleContext.AddProvider(_templatedChrome.Value, 590);
			_chromeProviderAdded = true;
		}
		_button.AddCssClass(TemplatedClass);
		_button.Child = widget;
	}

	internal override void RemoveTemplateWidget(Gtk.Widget widget)
	{
		_button.RemoveCssClass(TemplatedClass);
		if (ReferenceEquals(_button.Child, widget)) _button.Child = null!;
	}

	internal override void RestoreOwnContent()
	{
		_button.Label = AccessLabel(Content);
		RefreshPresentation();
	}
}
