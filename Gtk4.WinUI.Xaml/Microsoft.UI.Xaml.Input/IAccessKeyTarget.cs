namespace Microsoft.UI.Xaml.Input;

/// <summary>What the access key manager needs of an element that has an access key: a UIElement or a TextElement.</summary>
interface IAccessKeyTarget
{
	string AccessKey { get; }

	DependencyObject AccessKeyScopeOwner { get; }

	bool IsAccessKeyScope { get; }

	bool ExitDisplayModeOnAccessKeyInvoked { get; }

	void RaiseAccessKeyDisplayRequested(string pressedKeys);

	void RaiseAccessKeyDisplayDismissed();

	void RaiseAccessKeyInvoked(AccessKeyInvokedEventArgs args);

	/// <summary>What the key does when no handler took it.</summary>
	void InvokeAccessKeyDefault();
}
