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

/// <summary>The new value of an input control's "has validation errors" state.</summary>
public sealed class HasValidationErrorsChangedEventArgs
{
	internal HasValidationErrorsChangedEventArgs(bool newValue)
	{
		NewValue = newValue;
	}

	public bool NewValue { get; }
}

/// <summary>Marks a field that names a property of an input control, as the generated XAML metadata does.</summary>
[global::System.AttributeUsage(global::System.AttributeTargets.Field)]
public sealed class InputPropertyAttribute : global::System.Attribute
{
	/// <summary>The name of the input property.</summary>
	public string Name = string.Empty;

	public InputPropertyAttribute()
	{
	}
}
