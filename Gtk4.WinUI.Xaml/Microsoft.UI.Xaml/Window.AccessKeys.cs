using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

public partial class Window
{
	/// <summary>
	/// Feeds the key and press events of the window to the input sources of its islands, then to
	/// <see cref="AccessKeyManager"/>, and tells the FocusManager events about the window.
	/// </summary>
	void HookAccessKeys()
	{
		FocusManager.Attach(_peer);
		_peer.Closed += (s, e) => AccessKeyManager.OnWindowGone(this);
		_peer.Deactivated += (s, e) => AccessKeyManager.OnWindowGone(this);
		_peer.PreviewKeyDown += (s, e) =>
		{
#if !GTK4_UWP
			if (InputKeyboardSource.Raise(this, e, false))
				e.Handled = true;
#endif
			var key = KeyMap.ToVirtualKey(e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key);
			if (!e.Handled && AccessKeyManager.OnKeyDown(
				this, key, KeyMap.ToModifiers(WpfInput.Keyboard.Modifiers)))
				e.Handled = true;
		};
		_peer.PreviewKeyUp += (s, e) =>
		{
#if !GTK4_UWP
			if (InputKeyboardSource.Raise(this, e, true))
				e.Handled = true;
#endif
			AccessKeyManager.OnKeyUp(this, KeyMap.ToVirtualKey(e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key));
		};
		_peer.PreviewTextInput += (s, e) =>
		{
#if !GTK4_UWP
			if (InputKeyboardSource.RaiseText(this, e.Text))
				e.Handled = true;
#endif
		};
		_peer.AddHandler(Wpf.UIElement.PreviewMouseDownEvent,
			new WpfInput.MouseButtonEventHandler((s, e) => AccessKeyManager.OnPointerDown(this)), true);
	}
}
