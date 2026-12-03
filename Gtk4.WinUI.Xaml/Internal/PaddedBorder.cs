using ElementCssStyle = System.Windows.ElementCssStyle;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>The peer of a WinUI Border: a WPF border whose Padding also reaches the GTK widget.</summary>
sealed class PaddedBorder : WpfC.Border
{
	ElementCssStyle? _style;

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
