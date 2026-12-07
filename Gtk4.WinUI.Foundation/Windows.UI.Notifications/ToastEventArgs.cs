using System;
using Windows.Foundation.Collections;

namespace Windows.UI.Notifications;

public sealed class ToastActivatedEventArgs
{
	internal ToastActivatedEventArgs(string arguments, ValueSet userInput)
	{
		Arguments = arguments;
		UserInput = userInput;
	}

	public string Arguments { get; }

	public ValueSet UserInput { get; }
}

public sealed class ToastDismissedEventArgs
{
	internal ToastDismissedEventArgs(ToastDismissalReason reason)
	{
		Reason = reason;
	}

	public ToastDismissalReason Reason { get; }
}

public sealed class ToastFailedEventArgs
{
	internal ToastFailedEventArgs(Exception errorCode)
	{
		ErrorCode = errorCode;
	}

	public Exception ErrorCode { get; }
}
