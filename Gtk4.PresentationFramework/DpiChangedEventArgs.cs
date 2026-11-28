namespace System.Windows;

/// <summary>Data of a DpiChanged event: the DPI scale before and after the change.</summary>
public sealed class DpiChangedEventArgs : RoutedEventArgs
{
	internal DpiChangedEventArgs(DpiScale oldDpi, DpiScale newDpi, RoutedEvent routedEvent, object source)
		: base(routedEvent, source)
	{
		OldDpi = oldDpi;
		NewDpi = newDpi;
	}

	/// <summary>The DPI scale before the change.</summary>
	public DpiScale OldDpi { get; }

	/// <summary>The DPI scale after the change.</summary>
	public DpiScale NewDpi { get; }
}

/// <summary>Handles <see cref="DpiChangedEventArgs"/>.</summary>
public delegate void DpiChangedEventHandler(object sender, DpiChangedEventArgs e);
