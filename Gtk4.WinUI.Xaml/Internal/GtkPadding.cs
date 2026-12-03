using System;
using ElementCssStyle = System.Windows.ElementCssStyle;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>GTK 4 widgets take CSS padding, which the WPF peers store but do not apply.</summary>
static class GtkPadding
{
	public static void Apply(ref ElementCssStyle? style, Gtk.Widget widget, Wpf.Thickness padding)
	{
		style ??= new ElementCssStyle(widget);
		style.Update(padding == default(Wpf.Thickness)
			? string.Empty
			: $"padding: {Px(padding.Top)}px {Px(padding.Right)}px {Px(padding.Bottom)}px {Px(padding.Left)}px;");
		widget.QueueResize();
	}

	static int Px(double value) => (int)Math.Max(0, Math.Round(value));
}
