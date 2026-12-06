using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>When a control needs a pointer: never, once it is engaged, or whenever it has focus.</summary>
public enum RequiresPointer
{
	Never = 0,
	WhenEngaged = 1,
	WhenFocused = 2,
}

/// <summary>Arguments of FocusEngaged; setting Handled marks the engagement handled.</summary>
public sealed class FocusEngagedEventArgs : RoutedEventArgs
{
	internal FocusEngagedEventArgs()
	{
	}

	public bool Handled { get; set; }
}

public sealed class FocusDisengagedEventArgs : RoutedEventArgs
{
	internal FocusDisengagedEventArgs()
	{
	}
}
