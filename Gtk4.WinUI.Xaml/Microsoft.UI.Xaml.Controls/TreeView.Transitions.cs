using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Controls;

public partial class TreeView
{
	public static DependencyProperty ItemContainerTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(ItemContainerTransitions), typeof(TransitionCollection), typeof(TreeView), new PropertyMetadata(null!));

	/// <summary>The transitions of the item containers; stored only (the rows do not animate).</summary>
	public TransitionCollection ItemContainerTransitions
	{
		get => (TransitionCollection)GetValue(ItemContainerTransitionsProperty);
		set => SetValue(ItemContainerTransitionsProperty, value);
	}
}
