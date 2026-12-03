using Microsoft.UI.Xaml.Controls.Primitives;
using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

public partial class Button
{
	bool _flyoutHooked;

	public static DependencyProperty FlyoutProperty { get; } = DependencyProperty.Register(
		nameof(Flyout), typeof(FlyoutBase), typeof(Button), new PropertyMetadata(null!, OnFlyoutChanged));

	/// <summary>The flyout the button opens when it is clicked.</summary>
	public FlyoutBase Flyout
	{
		get => (FlyoutBase)GetValue(FlyoutProperty);
		set => SetValue(FlyoutProperty, value);
	}

	static void OnFlyoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var button = (Button)d;
		if (e.NewValue == null || button._flyoutHooked)
			return;
		button._flyoutHooked = true;
		((WpfP.ButtonBase)button.Peer).Click += (s, args) => button.Flyout?.ShowAt(button);
	}
}
