namespace System.Windows.Media;

public static partial class VisualTreeHelper
{
	/// <summary>
	/// The DPI scale <paramref name="visual"/> is rendered at: GTK's scale factor of its widget (an integer: 1 at 96 DPI,
	/// 2 on a 200 % display), or 1.0 for a visual with no widget yet.
	/// </summary>
	/// <exception cref="ArgumentNullException"/>
	public static DpiScale GetDpi(Visual visual)
	{
		if (visual == null) throw new ArgumentNullException(nameof(visual));
		double scale = visual is UIElement { HasBackingWidget: true } element ? Math.Max(1, element.Widget.ScaleFactor) : 1.0;
		return new DpiScale(scale, scale);
	}
}
