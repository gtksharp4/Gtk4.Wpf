using System;
using ElementCssStyle = System.Windows.ElementCssStyle;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>GTK 4 widgets take CSS padding (and corner radii), which the WPF peers store but do not apply.</summary>
static class GtkPadding
{
	public static void Apply(ref ElementCssStyle? style, Gtk.Widget widget, Wpf.Thickness padding, string extra = "")
	{
		style ??= new ElementCssStyle(widget);
		string declarations = padding == default(Wpf.Thickness)
			? string.Empty
			: $"padding: {Px(padding.Top)}px {Px(padding.Right)}px {Px(padding.Bottom)}px {Px(padding.Left)}px;";
		style.Update(declarations + extra);
		widget.QueueResize();
	}

	/// <summary>The CSS declaration of a corner radius (empty for square corners).</summary>
	public static string Radius(Wpf.CornerRadius radius) => radius == default(Wpf.CornerRadius)
		? string.Empty
		: $"border-radius: {Px(radius.TopLeft)}px {Px(radius.TopRight)}px {Px(radius.BottomRight)}px "
			+ $"{Px(radius.BottomLeft)}px;";

	static int Px(double value) => (int)Math.Max(0, Math.Round(value));
}
