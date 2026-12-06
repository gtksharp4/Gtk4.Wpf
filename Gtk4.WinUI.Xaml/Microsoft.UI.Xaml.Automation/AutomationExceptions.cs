using System;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>Thrown when a UI Automation client uses an element that is no longer in the automation tree.</summary>
public class ElementNotAvailableException : Exception
{
	public ElementNotAvailableException() : base("The element is not available.")
	{
	}

	public ElementNotAvailableException(string message) : base(message)
	{
	}

	public ElementNotAvailableException(string message, Exception innerException) : base(message, innerException)
	{
	}
}

/// <summary>Thrown when a UI Automation client uses a pattern of a disabled element.</summary>
public class ElementNotEnabledException : Exception
{
	public ElementNotEnabledException() : base("The element is not enabled.")
	{
	}

	public ElementNotEnabledException(string message) : base(message)
	{
	}

	public ElementNotEnabledException(string message, Exception innerException) : base(message, innerException)
	{
	}
}
