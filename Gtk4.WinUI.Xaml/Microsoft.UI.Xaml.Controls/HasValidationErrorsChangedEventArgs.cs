namespace Microsoft.UI.Xaml.Controls;

/// <summary>The new value of an input control's "has validation errors" state.</summary>
public sealed class HasValidationErrorsChangedEventArgs
{
	internal HasValidationErrorsChangedEventArgs(bool newValue)
	{
		NewValue = newValue;
	}

	public bool NewValue { get; }
}
