namespace System.Windows.Navigation;

/// <summary>Implemented by content that supplies a <see cref="CustomContentState"/> when it is navigated away from.</summary>
public interface IProvideCustomContentState
{
	/// <summary>Returns the state to journal, or null for none.</summary>
	CustomContentState? GetContentState();
}
