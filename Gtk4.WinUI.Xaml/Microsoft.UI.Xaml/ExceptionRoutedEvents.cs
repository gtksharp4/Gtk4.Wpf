namespace Microsoft.UI.Xaml;

public class ExceptionRoutedEventArgs : RoutedEventArgs
{
	internal ExceptionRoutedEventArgs(string errorMessage)
	{
		ErrorMessage = errorMessage;
	}

	public string ErrorMessage { get; }
}

public delegate void ExceptionRoutedEventHandler(object sender, ExceptionRoutedEventArgs e);
