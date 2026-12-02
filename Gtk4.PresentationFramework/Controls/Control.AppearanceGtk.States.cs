using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

public abstract partial class Control
{
	// WPF's Aero2 ButtonChrome triggers override a local Background on Button, RepeatButton and ToggleButton:
	// IsMouseOver, IsPressed (':active'), IsChecked (':checked') and IsEnabled=false. GTK expresses all four as
	// pseudo-classes. Gap: the Aero2 hover/pressed fade animations and the focus rectangle are not reproduced.
	string StateRules()
	{
		if (!HasAero2Chrome || !IsButtonFace(Widget) || ElementCssStyle.Background(this).Length == 0)
			return string.Empty;
		return ElementCssStyle.Join(
			State(":hover", "#BEE6FD", "#3C7FB1"),
			State(":active", "#C4E5F6", "#2C628B"),
			State(":checked", "#BCDDEE", "#245A83"),
			State(":disabled", "#F4F4F4", "#ADB2B5", "color: #838383;"));
	}

	// A button on the plain theme look (no local Background, no template drawn, not Fluent) would otherwise have no
	// hover or pressed face but the theme's near-invisible one. The faces ride on a shared provider and a class, not
	// a per-element provider, so a default button stays provider-free. Below the element provider (600): a local
	// Background brings its own state rules above.
	const string StateClass = "wpf-aero-button";
	const uint StatePriority = 580;

	static readonly Lazy<Gtk.CssProvider> _stateChrome = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			$"button.{StateClass}:not(.wpf-templated):hover {{ background-image: none; background-color: #BEE6FD; "
			+ "box-shadow: none; border-color: #3C7FB1; } "
			+ $"button.{StateClass}:not(.wpf-templated):active {{ background-image: none; background-color: #C4E5F6; "
			+ "box-shadow: none; border-color: #2C628B; } "
			+ $"button.{StateClass}:not(.wpf-templated):checked {{ background-image: none; background-color: #BCDDEE; "
			+ "box-shadow: none; border-color: #245A83; }");
		return provider;
	});

	bool _stateChromeAdded;

	/// <inheritdoc/>
	internal override void OnAppearanceRefreshed()
	{
		if (!HasAero2Chrome || !IsButtonFace(Widget)) return;
		var button = Widget;
		bool wanted = !(Template is { IsThemeTemplate: true });
		if (wanted == button.HasCssClass(StateClass)) return;
		if (!wanted)
		{
			button.RemoveCssClass(StateClass);
			return;
		}
		if (!_stateChromeAdded)
		{
			button.StyleContext.AddProvider(_stateChrome.Value, StatePriority);
			_stateChromeAdded = true;
		}
		button.AddCssClass(StateClass);
	}

	// MenuItem and DataGridColumnHeader also sit on a Gtk.Button, but their templates have no such triggers.
	bool HasAero2Chrome => (this is Button || this is RepeatButton || this is ToggleButton)
		&& !(this is CheckBox) && !(this is RadioButton);

	static string State(string pseudo, string background, string border, string extra = "") =>
		$"&{pseudo} {{ background-color: {background}; background-image: none; box-shadow: none; " +
		$"border-color: {border}; {extra}}}";
}
