using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

public partial class MenuFlyout
{
	public static DependencyProperty MenuFlyoutPresenterStyleProperty { get; } = DependencyProperty.Register(
		nameof(MenuFlyoutPresenterStyle), typeof(Style), typeof(MenuFlyout), new PropertyMetadata(null!));

	/// <summary>The style of the <see cref="MenuFlyoutPresenter"/> that shows the items (and each submenu).</summary>
	public Style MenuFlyoutPresenterStyle
	{
		get => (Style)GetValue(MenuFlyoutPresenterStyleProperty);
		set => SetValue(MenuFlyoutPresenterStyleProperty, value);
	}
}
