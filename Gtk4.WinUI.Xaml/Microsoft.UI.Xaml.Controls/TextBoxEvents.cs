using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public sealed class TextChangedEventArgs : RoutedEventArgs
{
	internal TextChangedEventArgs()
	{
	}
}

public delegate void TextChangedEventHandler(object sender, TextChangedEventArgs e);

public sealed class TextBoxTextChangingEventArgs
{
	internal TextBoxTextChangingEventArgs(bool isContentChanging)
	{
		IsContentChanging = isContentChanging;
	}

	public bool IsContentChanging { get; }
}

public sealed class TextBoxBeforeTextChangingEventArgs
{
	internal TextBoxBeforeTextChangingEventArgs(string newText)
	{
		NewText = newText;
	}

	public bool Cancel { get; set; }

	public string NewText { get; }
}

public sealed class PasswordBoxPasswordChangingEventArgs
{
	internal PasswordBoxPasswordChangingEventArgs(bool isContentChanging)
	{
		IsContentChanging = isContentChanging;
	}

	public bool IsContentChanging { get; }
}
