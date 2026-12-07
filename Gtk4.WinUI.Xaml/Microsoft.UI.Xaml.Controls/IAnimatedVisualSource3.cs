using Microsoft.UI.Composition;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// An animated visual source that can create its visual without the animations (to show a still frame cheaply) and
/// have them created later through <see cref="IAnimatedVisual2.CreateAnimations"/>. The
/// <see cref="AnimatedVisualPlayer"/> asks such a source for the animations.
/// </summary>
public interface IAnimatedVisualSource3
{
	IAnimatedVisual2 TryCreateAnimatedVisual(Compositor compositor, out object diagnostics, bool createAnimations);
}

/// <summary>
/// An animated visual source whose visual changes over time: <see cref="AnimatedVisualInvalidated"/> tells the
/// <see cref="AnimatedVisualPlayer"/> that showed it to create the visual again.
/// </summary>
public interface IDynamicAnimatedVisualSource : IAnimatedVisualSource
{
	event global::Windows.Foundation.TypedEventHandler<IDynamicAnimatedVisualSource, object> AnimatedVisualInvalidated;
}
