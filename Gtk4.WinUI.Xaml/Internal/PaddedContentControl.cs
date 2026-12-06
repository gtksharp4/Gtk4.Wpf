using ElementCssStyle = System.Windows.ElementCssStyle;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The peer of a ContentPresenter: a WPF content control whose Padding and corner radius also reach the GTK widget.
/// </summary>
sealed class PaddedContentControl : WpfC.ContentControl
{
	ElementCssStyle? _style;
	global::System.Windows.CornerRadius _radius;

	protected override Gtk.Widget CreateWidget()
	{
		var widget = base.CreateWidget();
		GtkPadding.Apply(ref _style, widget, Padding, GtkPadding.Radius(_radius));
		return widget;
	}

	public void ApplyPadding()
	{
		if (IsWidgetCreated)
			GtkPadding.Apply(ref _style, Widget, Padding, GtkPadding.Radius(_radius));
		InvalidateMeasure();
	}

	public void ApplyCornerRadius(global::System.Windows.CornerRadius radius)
	{
		_radius = radius;
		ApplyPadding();
	}
}
