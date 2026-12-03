using System;
using ElementCssStyle = System.Windows.ElementCssStyle;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The peer of a WinUI StackPanel: a WPF stack with Spacing and Padding, where collapsed children take no spacing.
/// </summary>
sealed class SpacedStackPanel : WpfC.StackPanel
{
	double _spacing;
	Wpf.Thickness _padding;

	public double Spacing
	{
		get => _spacing;
		set
		{
			if (_spacing == value) return;
			_spacing = value;
			ApplyToWidget();
			InvalidateMeasure();
		}
	}

	public Wpf.Thickness Padding
	{
		get => _padding;
		set
		{
			if (_padding == value) return;
			_padding = value;
			ApplyToWidget();
			InvalidateMeasure();
		}
	}

	Wpf.Thickness _border;
	string _borderCss = string.Empty;

	public void SetBorder(Wpf.Thickness thickness, string css)
	{
		if (_border == thickness && _borderCss == css) return;
		_border = thickness;
		_borderCss = css;
		ApplyToWidget();
		InvalidateMeasure();
	}

	// The space the content keeps clear of the edge: padding plus border.
	Wpf.Thickness Inset => PanelBorder.Add(_padding, _border);

	ElementCssStyle? _paddingStyle;

	// GTK places the children (the arranged rectangles do not move widgets), so the box carries the spacing, which
	// GTK leaves out for invisible children, and the padding as CSS.
	protected override Gtk.Widget CreateWidget()
	{
		var widget = base.CreateWidget();
		ApplyToWidget(widget);
		return widget;
	}

	void ApplyToWidget()
	{
		if (IsWidgetCreated)
			ApplyToWidget(Widget);
	}

	void ApplyToWidget(Gtk.Widget widget)
	{
		if (widget is Gtk.Box box)
		{
			int spacing = (int)Math.Max(0, Math.Round(_spacing));
			if (box.Spacing != spacing)
			{
				box.Spacing = spacing;
				box.QueueResize();
			}
		}
		GtkPadding.Apply(ref _paddingStyle, widget, Inset, _borderCss);
	}

	protected override Wpf.Size MeasureOverride(Wpf.Size availableSize)
	{
		bool vertical = Orientation == WpfC.Orientation.Vertical;
		double padW = Inset.Left + Inset.Right;
		double padH = Inset.Top + Inset.Bottom;
		double innerW = Deflate(availableSize.Width, padW);
		double innerH = Deflate(availableSize.Height, padH);
		double main = 0, cross = 0;
		int visible = 0;
		foreach (Wpf.UIElement child in Children)
		{
			child.Measure(vertical
				? new Wpf.Size(innerW, double.PositiveInfinity)
				: new Wpf.Size(double.PositiveInfinity, innerH));
			if (child.Visibility == Wpf.Visibility.Collapsed)
				continue;
			var desired = child.DesiredSize;
			if (visible++ > 0)
				main += _spacing;
			main += vertical ? desired.Height : desired.Width;
			cross = Math.Max(cross, vertical ? desired.Width : desired.Height);
		}
		return vertical ? new Wpf.Size(cross + padW, main + padH) : new Wpf.Size(main + padW, cross + padH);
	}

	protected override Wpf.Size ArrangeOverride(Wpf.Size finalSize)
	{
		bool vertical = Orientation == WpfC.Orientation.Vertical;
		double innerW = Math.Max(0, finalSize.Width - Inset.Left - Inset.Right);
		double innerH = Math.Max(0, finalSize.Height - Inset.Top - Inset.Bottom);
		double offset = vertical ? Inset.Top : Inset.Left;
		bool any = false;
		foreach (Wpf.UIElement child in Children)
		{
			if (child.Visibility == Wpf.Visibility.Collapsed)
			{
				child.Arrange(new Wpf.Rect(0, 0, 0, 0));
				continue;
			}
			if (any)
				offset += _spacing;
			any = true;
			var desired = child.DesiredSize;
			double length = vertical ? desired.Height : desired.Width;
			var slot = vertical
				? Slot(Inset.Left, offset, innerW, length)
				: Slot(offset, Inset.Top, length, innerH);
			child.Arrange(slot);
			offset += length;
		}
		return finalSize;
	}

	Wpf.Rect Slot(double x, double y, double width, double height)
	{
		if (!UseLayoutRounding)
			return new Wpf.Rect(x, y, width, height);
		double left = Round(x), top = Round(y);
		return new Wpf.Rect(left, top, Math.Max(0, Round(x + width) - left), Math.Max(0, Round(y + height) - top));
	}

	static double Round(double value) => Math.Floor(value + 0.5);

	static double Deflate(double available, double by) =>
		double.IsPositiveInfinity(available) ? available : Math.Max(0, available - by);
}
