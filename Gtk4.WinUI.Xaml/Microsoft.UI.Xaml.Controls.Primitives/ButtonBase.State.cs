using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public partial class ButtonBase
{
	bool _pressed;

	public static DependencyProperty ClickModeProperty { get; } = DependencyProperty.Register(
		nameof(ClickMode), typeof(ClickMode), typeof(ButtonBase), new PropertyMetadata(ClickMode.Release));

	public ClickMode ClickMode
	{
		get => (ClickMode)GetValue(ClickModeProperty);
		set => SetValue(ClickModeProperty, value);
	}

	/// <summary>Whether the pointer is over the button.</summary>
	public bool IsPointerOver => ((WpfP.ButtonBase)Peer).IsMouseOver;

	/// <summary>Whether the button is held down by the pointer.</summary>
	public bool IsPressed => _pressed;

	void HookPressState()
	{
		var peer = (WpfP.ButtonBase)Peer;
		peer.PreviewMouseLeftButtonDown += (s, e) => _pressed = true;
		peer.PreviewMouseLeftButtonUp += (s, e) => _pressed = false;
		peer.MouseLeave += (s, e) => _pressed = false;
	}

	void ApplyStateToPeer(DependencyProperty dp, object? value)
	{
		if (dp == ClickModeProperty)
			((WpfP.ButtonBase)Peer).ClickMode = (System.Windows.Controls.ClickMode)(int)(ClickMode)value!;
	}
}
