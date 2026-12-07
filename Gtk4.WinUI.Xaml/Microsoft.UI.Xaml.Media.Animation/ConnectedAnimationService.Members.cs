using global::Microsoft.UI.Composition;

namespace Microsoft.UI.Xaml.Media.Animation;

public sealed partial class ConnectedAnimationService
{
	/// <summary>
	/// The easing of connected animations. Stored: the layer draws no connected animation (see
	/// <see cref="ConnectedAnimation"/>), so there is no motion to ease.
	/// </summary>
	public CompositionEasingFunction DefaultEasingFunction { get; set; } = null!;
}
