namespace Microsoft.UI.Xaml.Controls;

/// <summary>The transition provider of the inner <see cref="ItemsRepeater"/>; see <see cref="ItemsRepeater.ItemTransitionProvider"/>.</summary>
public partial class ItemsView
{
	public static DependencyProperty ItemTransitionProviderProperty { get; } = DependencyProperty.Register(
		nameof(ItemTransitionProvider), typeof(ItemCollectionTransitionProvider), typeof(ItemsView),
		new PropertyMetadata(null!, (d, e) =>
			((ItemsView)d)._repeater.ItemTransitionProvider = (ItemCollectionTransitionProvider)e.NewValue));

	public ItemCollectionTransitionProvider ItemTransitionProvider
	{
		get => (ItemCollectionTransitionProvider)GetValue(ItemTransitionProviderProperty);
		set => SetValue(ItemTransitionProviderProperty, value);
	}
}
