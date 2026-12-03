namespace System.Windows.Controls.Primitives;

public abstract partial class ButtonBase
{
	// A layer above the engine (the WinUI layer) draws these buttons from a template: the GTK widget keeps the click,
	// toggle, focus and keyboard handling and its own chrome (and a check indicator) is dropped. Off by default, so
	// the look of WPF ToggleButton, CheckBox, RadioButton and RepeatButton is unchanged.
	const string TemplatedHostClass = "wpf-templated-host";

	static readonly Lazy<Gtk.CssProvider> _templatedHostChrome = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			"button.wpf-templated-host, checkbutton.wpf-templated-host, button.wpf-templated-host:hover, "
			+ "button.wpf-templated-host:active, button.wpf-templated-host:checked, button.wpf-templated-host:disabled, "
			+ "button.wpf-templated-host:focus, checkbutton.wpf-templated-host:hover, checkbutton.wpf-templated-host:checked "
			+ "{ background: none; background-image: none; background-color: transparent; border: none; "
			+ "box-shadow: none; outline: none; padding: 0; margin: 0; min-height: 0; min-width: 0; "
			+ "border-radius: 0; border-spacing: 0; } "
			+ "check.wpf-templated-host, radio.wpf-templated-host, check.wpf-templated-host:checked, "
			+ "radio.wpf-templated-host:checked, check.wpf-templated-host:indeterminate { min-width: 0; min-height: 0; margin: 0; padding: 0; "
			+ "border: none; background: none; box-shadow: none; opacity: 0; -gtk-icon-source: none; "
			+ "-gtk-icon-size: 0; color: transparent; }");
		return provider;
	});

	bool _templatedHostProviderAdded;

	/// <summary>Whether this button shows an application template drawn by a layer above (see the class comment).</summary>
	internal bool HostsTemplate { get; set; }

	/// <summary>The GTK button widget a template root is put into (the widget is not assigned yet while it is created).</summary>
	internal virtual Gtk.Widget? NativeButton => null;

	internal override bool CanHostTemplateRoot => HostsTemplate && GtkWidgetReady;

	internal override bool ShowsTemplateRoot => HostsTemplate && Template is { IsThemeTemplate: false };

	internal override void AddTemplateWidget(Gtk.Widget widget)
	{
		if (!_templatedHostProviderAdded)
		{
			NativeButton!.StyleContext.AddProvider(_templatedHostChrome.Value, 590);
			_templatedHostProviderAdded = true;
		}
		NativeButton!.AddCssClass(TemplatedHostClass);
		HideIndicator(NativeButton, add: true);
		SetNativeChild(widget);
	}

	internal override void RemoveTemplateWidget(Gtk.Widget widget)
	{
		NativeButton!.RemoveCssClass(TemplatedHostClass);
		HideIndicator(NativeButton, add: false);
		SetNativeChild(null);
	}

	// A provider on a widget styles that widget only, so the check or radio indicator of a GTK check button gets it too.
	void HideIndicator(Gtk.Widget? button, bool add)
	{
		for (var child = button?.FirstChild; child != null; child = child.NextSibling)
			if (child.CssName is "check" or "radio")
			{
				if (add)
				{
					child.StyleContext.AddProvider(_templatedHostChrome.Value, 590);
					child.AddCssClass(TemplatedHostClass);
				}
				else
				{
					child.StyleContext.RemoveProvider(_templatedHostChrome.Value);
					child.RemoveCssClass(TemplatedHostClass);
				}
			}
	}

	// SetGtkChild yields while a template root is hosted, so the root itself is put in directly.
	void SetNativeChild(Gtk.Widget? child)
	{
		switch (NativeButton)
		{
			case Gtk.Button button: button.Child = child!; break;
			case Gtk.CheckButton check: check.Child = child!; break;
		}
	}

	internal override void RestoreOwnContent()
	{
		SetGtkLabel(AccessLabel(Content));
		RefreshPresentation();
	}
}
