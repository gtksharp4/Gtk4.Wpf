using Microsoft.UI.Xaml.Input;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

public partial class Window
{
	/// <summary>Feeds the key and press events of the window to <see cref="AccessKeyManager"/>.</summary>
	void HookAccessKeys()
	{
		FocusManager.Attach(_peer);
		_peer.PreviewKeyDown += (s, e) =>
		{
			var key = KeyMap.ToVirtualKey(e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key);
			if (!e.Handled && AccessKeyManager.OnKeyDown(
				this, key, KeyMap.ToModifiers(WpfInput.Keyboard.Modifiers)))
				e.Handled = true;
		};
		_peer.PreviewKeyUp += (s, e) =>
			AccessKeyManager.OnKeyUp(this, KeyMap.ToVirtualKey(e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key));
		_peer.AddHandler(Wpf.UIElement.PreviewMouseDownEvent,
			new WpfInput.MouseButtonEventHandler((s, e) => AccessKeyManager.OnPointerDown(this)), true);
	}
}
