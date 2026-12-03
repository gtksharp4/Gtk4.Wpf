using Microsoft.UI.Xaml.Controls.Primitives;
using WpfP = System.Windows.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

public partial class Button
{
	bool _flyoutHooked;

	public static DependencyProperty FlyoutProperty { get; } = DependencyProperty.Register(
		nameof(Flyout), typeof(FlyoutBase), typeof(Button), new PropertyMetadata(null!));

	/// <summary>The flyout the button opens when it is clicked.</summary>
	public FlyoutBase Flyout
	{
		get => (FlyoutBase)GetValue(FlyoutProperty);
		set
		{
			SetValue(FlyoutProperty, value);
			if (value != null && !_flyoutHooked)
			{
				_flyoutHooked = true;
				((WpfP.ButtonBase)Peer).Click += (s, e) => Flyout?.ShowAt(this);
			}
		}
	}
}
