using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public class Canvas : Panel
{
	public Canvas()
	{
	}

	public static DependencyProperty LeftProperty { get; } = DependencyProperty.RegisterAttached(
		"Left", typeof(double), typeof(Canvas),
		new PropertyMetadata(0.0, (d, e) => Apply(d, p => WpfC.Canvas.SetLeft(p, (double)e.NewValue))));

	public static DependencyProperty TopProperty { get; } = DependencyProperty.RegisterAttached(
		"Top", typeof(double), typeof(Canvas),
		new PropertyMetadata(0.0, (d, e) => Apply(d, p => WpfC.Canvas.SetTop(p, (double)e.NewValue))));

	public static DependencyProperty ZIndexProperty { get; } = DependencyProperty.RegisterAttached(
		"ZIndex", typeof(int), typeof(Canvas),
		new PropertyMetadata(0, (d, e) => Apply(d, p => WpfC.Panel.SetZIndex(p, (int)e.NewValue))));

	public static double GetLeft(UIElement element) => (double)Check(element).GetValue(LeftProperty);

	public static void SetLeft(UIElement element, double length) => Check(element).SetValue(LeftProperty, length);

	public static double GetTop(UIElement element) => (double)Check(element).GetValue(TopProperty);

	public static void SetTop(UIElement element, double length) => Check(element).SetValue(TopProperty, length);

	public static int GetZIndex(UIElement element) => (int)Check(element).GetValue(ZIndexProperty);

	public static void SetZIndex(UIElement element, int value) => Check(element).SetValue(ZIndexProperty, value);

	static UIElement Check(UIElement element) =>
		element ?? throw new global::System.ArgumentNullException(nameof(element));

	static void Apply(DependencyObject d, global::System.Action<Wpf.UIElement> apply)
	{
		if (d is UIElement element)
			apply(element.Peer);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Canvas();
}
