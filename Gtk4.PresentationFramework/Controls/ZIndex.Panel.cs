namespace System.Windows.Controls;

// Panel.ZIndex (new file so lane-a Panel*.cs stay untouched). GTK gap: stored only; children keep GTK's order.
public abstract partial class Panel
{
	/// <summary>Identifies the ZIndex attached property (default 0).</summary>
	public static readonly DependencyProperty ZIndexProperty = DependencyProperty.RegisterAttached(
		"ZIndex", typeof(int), typeof(Panel), new FrameworkPropertyMetadata(0));

	/// <summary>Gets the z-order of <paramref name="element"/> among its siblings.</summary>
	public static int GetZIndex(UIElement element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return (int)element.GetValue(ZIndexProperty)!;
	}

	/// <summary>Sets the z-order of <paramref name="element"/> among its siblings.</summary>
	public static void SetZIndex(UIElement element, int value)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		element.SetValue(ZIndexProperty, value);
	}
}
