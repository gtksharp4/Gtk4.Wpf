namespace Microsoft.UI.Xaml.Controls;

/// <summary>Hosts any element in a <see cref="CommandBar"/> as a command-bar element (primary commands).</summary>
public partial class AppBarElementContainer : ContentControl, ICommandBarElement
#if GTK4_UWP
	, ICommandBarElement2
#endif
{
	public AppBarElementContainer()
	{
	}

	public static DependencyProperty DynamicOverflowOrderProperty { get; } = DependencyProperty.Register(
		nameof(DynamicOverflowOrder), typeof(int), typeof(AppBarElementContainer), new PropertyMetadata(0));

	public static DependencyProperty IsCompactProperty { get; } = DependencyProperty.Register(
		nameof(IsCompact), typeof(bool), typeof(AppBarElementContainer), new PropertyMetadata(false));

	public static DependencyProperty IsInOverflowProperty { get; } = DependencyProperty.Register(
		nameof(IsInOverflow), typeof(bool), typeof(AppBarElementContainer), new PropertyMetadata(false));

	public int DynamicOverflowOrder
	{
		get => (int)GetValue(DynamicOverflowOrderProperty);
		set => SetValue(DynamicOverflowOrderProperty, value);
	}

	public bool IsCompact
	{
		get => (bool)GetValue(IsCompactProperty);
		set => SetValue(IsCompactProperty, value);
	}

	public bool IsInOverflow => (bool)GetValue(IsInOverflowProperty);
}
