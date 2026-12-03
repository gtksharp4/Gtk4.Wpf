using ElementCssStyle = System.Windows.ElementCssStyle;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>The peer of a WinUI Grid: a WPF grid whose widget also carries the panel border as CSS.</summary>
sealed class BorderedGrid : WpfC.Grid
{
	ElementCssStyle? _style;
	string _border = string.Empty;

	protected override Gtk.Widget CreateWidget()
	{
		var widget = base.CreateWidget();
		_style = new ElementCssStyle(widget);
		_style.Update(_border);
		return widget;
	}

	public void SetBorder(string css)
	{
		if (_border == css)
			return;
		_border = css;
		if (IsWidgetCreated)
		{
			_style ??= new ElementCssStyle(Widget);
			_style.Update(css);
			Widget.QueueResize();
		}
	}
}
