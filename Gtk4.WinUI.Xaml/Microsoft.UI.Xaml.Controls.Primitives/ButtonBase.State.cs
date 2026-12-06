using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public partial class ButtonBase
{
	public static DependencyProperty ClickModeProperty { get; } = DependencyProperty.Register(
		nameof(ClickMode), typeof(ClickMode), typeof(ButtonBase), new PropertyMetadata(ClickMode.Release));

	public ClickMode ClickMode
	{
		get => (ClickMode)GetValue(ClickModeProperty);
		set => SetValue(ClickModeProperty, value);
	}

	public static DependencyProperty IsPointerOverProperty { get; } = DependencyProperty.Register(
		nameof(IsPointerOver), typeof(bool), typeof(ButtonBase), new PropertyMetadata(false));

	public static DependencyProperty IsPressedProperty { get; } = DependencyProperty.Register(
		nameof(IsPressed), typeof(bool), typeof(ButtonBase), new PropertyMetadata(false));

	/// <summary>Whether the pointer is over the button.</summary>
	public bool IsPointerOver => (bool)GetValue(IsPointerOverProperty);

	/// <summary>Whether the button is held down by the pointer.</summary>
	public bool IsPressed => (bool)GetValue(IsPressedProperty);

	void HookPressState()
	{
		var peer = (WpfP.ButtonBase)Peer;
		peer.PreviewMouseLeftButtonDown += (s, e) => SetValue(IsPressedProperty, true);
		peer.PreviewMouseLeftButtonUp += (s, e) => SetValue(IsPressedProperty, false);
		peer.MouseEnter += (s, e) => SetValue(IsPointerOverProperty, true);
		peer.MouseLeave += (s, e) =>
		{
			SetValue(IsPointerOverProperty, false);
			SetValue(IsPressedProperty, false);
		};
	}

	void ApplyStateToPeer(DependencyProperty dp, object? value)
	{
		if (dp == ClickModeProperty)
			((WpfP.ButtonBase)Peer).ClickMode = (global::System.Windows.Controls.ClickMode)(int)(ClickMode)value!;
	}
}
