namespace System.Windows.Automation;

public static partial class AutomationProperties
{
	/// <summary>
	/// The accessibility view of an element: 0 raw (neither control nor content), 1 control, 2 content. Unset
	/// by default, which leaves the peer's own answer. WPF has no such property; the WinUI layer sets it.
	/// </summary>
	internal static readonly DependencyProperty AccessibilityViewProperty =
		DependencyProperty.RegisterAttached("AccessibilityView", typeof(int?), typeof(AutomationProperties),
			new PropertyMetadata(null));

	internal static int? AccessibilityViewOf(DependencyObject element) =>
		(int?)element.GetValue(AccessibilityViewProperty);

	internal static void SetAccessibilityView(DependencyObject element, int? value) =>
		element.SetValue(AccessibilityViewProperty, value);
}
