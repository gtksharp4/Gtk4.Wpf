namespace Microsoft.UI.Xaml.Controls;

public sealed partial class ItemsStackPanel
{
	public static DependencyProperty AreStickyGroupHeadersEnabledProperty { get; } = DependencyProperty.Register(
		nameof(AreStickyGroupHeadersEnabled), typeof(bool), typeof(ItemsStackPanel), new PropertyMetadata(true));

	/// <summary>Stored only: a ListView has no grouped items, so there are no group headers to keep in view.</summary>
	public bool AreStickyGroupHeadersEnabled
	{
		get => (bool)GetValue(AreStickyGroupHeadersEnabledProperty);
		set => SetValue(AreStickyGroupHeadersEnabledProperty, value);
	}
}
