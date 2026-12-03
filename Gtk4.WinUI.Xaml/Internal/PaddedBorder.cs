using ElementCssStyle = System.Windows.ElementCssStyle;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>The peer of a WinUI Border: a WPF border whose Padding also reaches the GTK widget.</summary>
sealed class PaddedBorder : WpfC.Border
{
	ElementCssStyle? _style;

	/// <summary>
	/// A WinUI Border has no border until it has a thickness; the GTK theme's own frame rule must not draw one.
	/// </summary>
	internal override string BuildAppearanceCss()
	{
		string css = base.BuildAppearanceCss();
		return css.Contains("border-width") ? css : (css + " border-width: 0;").TrimStart();
	}

	protected override Gtk.Widget CreateWidget()
	{
		var widget = base.CreateWidget();
		GtkPadding.Apply(ref _style, widget, Padding);
		return widget;
	}

	public void ApplyPadding()
	{
		if (IsWidgetCreated)
			GtkPadding.Apply(ref _style, Widget, Padding);
	}
}
