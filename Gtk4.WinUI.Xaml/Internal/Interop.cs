using System;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml;

/// <summary>Conversions between the WinUI surface types and the WPF peer types.</summary>
static class PeerInterop
{
	public static Wpf.Thickness ToWpf(this Thickness t) => new Wpf.Thickness(t.Left, t.Top, t.Right, t.Bottom);

	public static Wpf.CornerRadius ToWpf(this CornerRadius c) =>
		new Wpf.CornerRadius(c.TopLeft, c.TopRight, c.BottomRight, c.BottomLeft);

	public static Wpf.GridLength ToWpf(this GridLength g) => g.GridUnitType switch
	{
		GridUnitType.Auto => Wpf.GridLength.Auto,
		GridUnitType.Star => new Wpf.GridLength(g.Value, Wpf.GridUnitType.Star),
		_ => new Wpf.GridLength(g.Value, Wpf.GridUnitType.Pixel),
	};

	public static Wpf.Visibility ToWpf(this Visibility v) =>
		v == Visibility.Collapsed ? Wpf.Visibility.Collapsed : Wpf.Visibility.Visible;

	public static Wpf.HorizontalAlignment ToWpf(this HorizontalAlignment a) => (Wpf.HorizontalAlignment)(int)a;

	public static Wpf.VerticalAlignment ToWpf(this VerticalAlignment a) => (Wpf.VerticalAlignment)(int)a;

	public static Wpf.FontWeight ToWpf(this global::Windows.UI.Text.FontWeight w) =>
		Wpf.FontWeight.FromOpenTypeWeight(w.Weight);

	public static Wpf.TextWrapping ToWpf(this TextWrapping w) => w switch
	{
		TextWrapping.NoWrap => Wpf.TextWrapping.NoWrap,
		TextWrapping.WrapWholeWords => Wpf.TextWrapping.WrapWithOverflow,
		_ => Wpf.TextWrapping.Wrap,
	};

	public static WpfMedia.Color ToWpf(this global::Windows.UI.Color c) => WpfMedia.Color.FromArgb(c.A, c.R, c.G, c.B);

	public static WpfMedia.Brush ToWpf(this Brush? brush) => brush?.ToWpfBrush()!;

	public static global::Windows.Foundation.Size ToWinUI(this Wpf.Size s) =>
		new global::Windows.Foundation.Size(
			double.IsNaN(s.Width) || s.Width < 0 ? 0 : s.Width, double.IsNaN(s.Height) || s.Height < 0 ? 0 : s.Height);

	/// <summary>An element as a WPF content object: its peer, or the value itself.</summary>
	public static object? PeerOrSelf(object? content) => content is UIElement element ? element.Peer : content;
}
