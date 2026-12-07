using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>The transitions that play on the child when the popup opens, and the (stored) system backdrop.</summary>
public sealed partial class Popup
{
	public static DependencyProperty ChildTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(ChildTransitions), typeof(TransitionCollection), typeof(Popup), new PropertyMetadata(null!));

#if !GTK4_UWP
	public static DependencyProperty SystemBackdropProperty { get; } = DependencyProperty.Register(
		nameof(SystemBackdrop), typeof(SystemBackdrop), typeof(Popup), new PropertyMetadata(null!));
#endif

	/// <summary>The transitions that play on <see cref="Child"/> each time the popup opens.</summary>
	public TransitionCollection ChildTransitions
	{
		get => (TransitionCollection)GetValue(ChildTransitionsProperty);
		set => SetValue(ChildTransitionsProperty, value);
	}

#if !GTK4_UWP
	/// <summary>Stored: a popup has no composition backdrop on GTK; the child keeps its own background.</summary>
	public SystemBackdrop SystemBackdrop
	{
		get => (SystemBackdrop)GetValue(SystemBackdropProperty);
		set => SetValue(SystemBackdropProperty, value);
	}
#endif

	void PlayChildTransitions()
	{
		if (Child != null && ChildTransitions != null)
			ThemeTransitionPlayer.PlayElementEnter(Child, ChildTransitions);
	}
}
