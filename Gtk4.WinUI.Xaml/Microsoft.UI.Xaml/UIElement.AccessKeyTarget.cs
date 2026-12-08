using Microsoft.UI.Xaml.Input;

namespace Microsoft.UI.Xaml;

public partial class UIElement : IAccessKeyTarget
{
	void IAccessKeyTarget.RaiseAccessKeyDisplayRequested(string pressedKeys) => RaiseAccessKeyDisplayRequested(pressedKeys);

	void IAccessKeyTarget.RaiseAccessKeyDisplayDismissed() => RaiseAccessKeyDisplayDismissed();

	void IAccessKeyTarget.RaiseAccessKeyInvoked(AccessKeyInvokedEventArgs args) => RaiseAccessKeyInvoked(args);

	void IAccessKeyTarget.InvokeAccessKeyDefault() => InvokeAccessKeyDefault();
}
