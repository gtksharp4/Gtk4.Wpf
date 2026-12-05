using System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The AreCheckStatesEnabled attached property of a MenuFlyoutSubItem: stored. The radio mark column of the layer's
/// menus is always laid out, so it changes nothing visible.
/// </summary>
public partial class RadioMenuFlyoutItem
{
	public static DependencyProperty AreCheckStatesEnabledProperty { get; } = DependencyProperty.RegisterAttached(
		"AreCheckStatesEnabled", typeof(bool), typeof(RadioMenuFlyoutItem), new PropertyMetadata(false));

	public static bool GetAreCheckStatesEnabled(MenuFlyoutSubItem @object)
	{
		if (@object == null) throw new ArgumentNullException(nameof(@object));
		return (bool)@object.GetValue(AreCheckStatesEnabledProperty);
	}

	public static void SetAreCheckStatesEnabled(MenuFlyoutSubItem @object, bool value)
	{
		if (@object == null) throw new ArgumentNullException(nameof(@object));
		@object.SetValue(AreCheckStatesEnabledProperty, value);
	}
}
