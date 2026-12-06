namespace Microsoft.UI;

/// <summary>Handles the closing notifications of a <see cref="IClosableNotifier"/>.</summary>
public delegate void ClosableNotifierHandler();

/// <summary>An object that tells when it is closed.</summary>
public interface IClosableNotifier
{
	bool IsClosed { get; }

	event ClosableNotifierHandler Closed;

	event ClosableNotifierHandler FrameworkClosed;
}
