namespace Microsoft.UI.Xaml.Input;

/// <summary>Raised on an element whose access key should be shown (or narrowed) in display mode.</summary>
public sealed class AccessKeyDisplayRequestedEventArgs
{
	public AccessKeyDisplayRequestedEventArgs() : this(string.Empty)
	{
	}

	internal AccessKeyDisplayRequestedEventArgs(string pressedKeys)
	{
		PressedKeys = pressedKeys;
	}

	/// <summary>The access key characters typed so far in display mode; empty when display mode just started.</summary>
	public string PressedKeys { get; }
}

/// <summary>Raised on an element whose access key is no longer to be shown.</summary>
public sealed class AccessKeyDisplayDismissedEventArgs
{
	public AccessKeyDisplayDismissedEventArgs()
	{
	}
}

/// <summary>Raised on an element when its access key was typed. <see cref="Handled"/> skips the default action.</summary>
public sealed class AccessKeyInvokedEventArgs
{
	public AccessKeyInvokedEventArgs()
	{
	}

	public bool Handled { get; set; }
}
