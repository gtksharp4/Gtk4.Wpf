using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	public static DependencyProperty CompositeModeProperty { get; } = DependencyProperty.Register(
		nameof(CompositeMode), typeof(ElementCompositeMode), typeof(UIElement),
		new PropertyMetadata(ElementCompositeMode.Inherit));

	public static DependencyProperty HighContrastAdjustmentProperty { get; } = DependencyProperty.Register(
		nameof(HighContrastAdjustment), typeof(ElementHighContrastAdjustment), typeof(UIElement),
		new PropertyMetadata(ElementHighContrastAdjustment.Application));

	/// <summary>
	/// Stored and not applied: every element is composited source-over, as for <see cref="ElementCompositeMode.Inherit"/>
	/// and <see cref="ElementCompositeMode.SourceOver"/>. <see cref="ElementCompositeMode.MinBlend"/> needs the
	/// backdrop of the element, which GTK does not offer to a widget's snapshot.
	/// </summary>
	public ElementCompositeMode CompositeMode
	{
		get => (ElementCompositeMode)GetValue(CompositeModeProperty);
		set => SetValue(CompositeModeProperty, value);
	}

	/// <summary>
	/// Stored and not applied: the layer does not recolor elements in a high contrast theme. Defaults to
	/// <see cref="ElementHighContrastAdjustment.Application"/>.
	/// </summary>
	public ElementHighContrastAdjustment HighContrastAdjustment
	{
		get => (ElementHighContrastAdjustment)GetValue(HighContrastAdjustmentProperty);
		set => SetValue(HighContrastAdjustmentProperty, value);
	}
}
