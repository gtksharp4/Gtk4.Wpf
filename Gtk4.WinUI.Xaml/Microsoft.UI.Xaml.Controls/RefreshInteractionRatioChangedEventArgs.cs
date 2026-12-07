namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// How far the pull gesture of a refresh visualizer has gone, 0 to 1. The layer has no pull gesture, so a visualizer
/// never raises it; the type exists so that code that takes the arguments compiles and can be constructed by the layer.
/// </summary>
public sealed class RefreshInteractionRatioChangedEventArgs
{
	internal RefreshInteractionRatioChangedEventArgs(double interactionRatio)
	{
		InteractionRatio = interactionRatio;
	}

	public double InteractionRatio { get; }
}
