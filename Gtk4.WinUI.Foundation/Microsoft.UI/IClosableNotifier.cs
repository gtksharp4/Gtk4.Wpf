namespace Microsoft.UI;

/// <summary>Handles the <see cref="IClosableNotifier"/> closed events.</summary>
public delegate void ClosableNotifierHandler();

/// <summary>An object that tells its users when it is closed.</summary>
public interface IClosableNotifier
{
	bool IsClosed { get; }

	event ClosableNotifierHandler Closed;

	event ClosableNotifierHandler FrameworkClosed;
}
