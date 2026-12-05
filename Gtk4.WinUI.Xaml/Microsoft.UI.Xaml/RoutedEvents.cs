namespace Microsoft.UI.Xaml;

public class RoutedEventArgs
{
	public RoutedEventArgs()
	{
	}

	public object OriginalSource { get; internal set; } = null!;
}

public delegate void RoutedEventHandler(object sender, RoutedEventArgs e);

public sealed class UnhandledExceptionEventArgs
{
	internal UnhandledExceptionEventArgs(global::System.Exception exception)
	{
		Exception = exception;
		Message = exception.Message;
	}

	public global::System.Exception Exception { get; }

	public string Message { get; }

	public bool Handled { get; set; }
}

public delegate void UnhandledExceptionEventHandler(object sender, UnhandledExceptionEventArgs e);

public sealed class WindowEventArgs
{
	internal WindowEventArgs()
	{
	}

	public bool Handled { get; set; }
}

public sealed class WindowActivatedEventArgs
{
	internal WindowActivatedEventArgs(WindowActivationState state)
	{
		WindowActivationState = state;
	}

	public bool Handled { get; set; }

	public WindowActivationState WindowActivationState { get; }
}
