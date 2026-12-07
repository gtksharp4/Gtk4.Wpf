using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Controls;

public partial class Border
{
	public static DependencyProperty ChildTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(ChildTransitions), typeof(TransitionCollection), typeof(Border), new PropertyMetadata(null!));

	/// <summary>The theme transitions played for the child when it is set on a loaded border (it enters animated).</summary>
	public TransitionCollection ChildTransitions
	{
		get => (TransitionCollection)GetValue(ChildTransitionsProperty);
		set => SetValue(ChildTransitionsProperty, value);
	}

	/// <summary>How a change of <see cref="Background"/> animates; stored only (see <see cref="BrushTransition"/>).</summary>
	public BrushTransition BackgroundTransition { get; set; } = null!;
}

public partial class Grid
{
	public static DependencyProperty BackgroundSizingProperty { get; } = DependencyProperty.Register(
		nameof(BackgroundSizing), typeof(BackgroundSizing), typeof(Grid),
		new PropertyMetadata(BackgroundSizing.InnerBorderEdge));

	/// <summary>Stored only: the peer always paints the background under the border (OuterBorderEdge).</summary>
	public BackgroundSizing BackgroundSizing
	{
		get => (BackgroundSizing)GetValue(BackgroundSizingProperty);
		set => SetValue(BackgroundSizingProperty, value);
	}
}
