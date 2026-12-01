using System;

namespace System.Windows.Controls;

public partial class TextBox
{
	const string ExplicitHeightClass = "wpf-explicit-height";

	// The GTK theme gives an entry a min-height (Adwaita: 34 px) and vertical padding; GTK never allocates below a
	// widget's minimum, so a TextBox with Height="23" (WPF's usual single-line height) stood 34 px tall. With an
	// explicit Height the entry drops both and takes the height it is given.
	static readonly Lazy<Gtk.CssProvider> _explicitHeight = new Lazy<Gtk.CssProvider>(() =>
	{
		var provider = new Gtk.CssProvider();
		provider.LoadFromData(
			$"entry.{ExplicitHeightClass} {{ min-height: 0; padding-top: 0; padding-bottom: 0; }}");
		return provider;
	});

	bool _explicitHeightProvider;

	void ApplyExplicitHeight()
	{
		if (_entry == null) return;
		if (double.IsNaN(Height))
		{
			_entry.RemoveCssClass(ExplicitHeightClass);
			return;
		}
		if (!_explicitHeightProvider)
		{
			_entry.StyleContext.AddProvider(_explicitHeight.Value, 590);
			_explicitHeightProvider = true;
		}
		_entry.AddCssClass(ExplicitHeightClass);
	}

	/// <inheritdoc/>
	protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (e.Property == HeightProperty) ApplyExplicitHeight();
	}
}
