using System;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>Where a group header sits next to its items.</summary>
public enum GroupHeaderPlacement
{
	Top = 0,
	Left = 1,
}

/// <summary>
/// Attached property for the template of a control that sits next to another one. The value is stored: the layer's
/// templates do not round the corners of the controls by it.
/// </summary>
public sealed class AutoSuggestBoxHelper
{
	internal AutoSuggestBoxHelper()
	{
	}

	public static DependencyProperty KeepInteriorCornersSquareProperty { get; } = DependencyProperty.RegisterAttached(
		"KeepInteriorCornersSquare", typeof(bool), typeof(AutoSuggestBoxHelper), new PropertyMetadata(false));

	public static bool GetKeepInteriorCornersSquare(AutoSuggestBox autoSuggestBox) =>
		(bool)Check(autoSuggestBox).GetValue(KeepInteriorCornersSquareProperty);

	public static void SetKeepInteriorCornersSquare(AutoSuggestBox autoSuggestBox, bool value) =>
		Check(autoSuggestBox).SetValue(KeepInteriorCornersSquareProperty, value);

	static DependencyObject Check(DependencyObject element) =>
		element ?? throw new ArgumentNullException(nameof(element));
}

/// <summary>Like <see cref="AutoSuggestBoxHelper"/>, for a <see cref="ComboBox"/>; the value is stored.</summary>
public sealed class ComboBoxHelper
{
	internal ComboBoxHelper()
	{
	}

	public static DependencyProperty KeepInteriorCornersSquareProperty { get; } = DependencyProperty.RegisterAttached(
		"KeepInteriorCornersSquare", typeof(bool), typeof(ComboBoxHelper), new PropertyMetadata(false));

	public static bool GetKeepInteriorCornersSquare(ComboBox comboBox) =>
		(bool)Check(comboBox).GetValue(KeepInteriorCornersSquareProperty);

	public static void SetKeepInteriorCornersSquare(ComboBox comboBox, bool value) =>
		Check(comboBox).SetValue(KeepInteriorCornersSquareProperty, value);

	static DependencyObject Check(DependencyObject element) =>
		element ?? throw new ArgumentNullException(nameof(element));
}

/// <summary>
/// The control type a command of a command bar flyout reports (Button by default). The value is stored; the automation
/// peers of the layer report the type of their own control.
/// </summary>
public static class CommandBarFlyoutCommandBarAutomationProperties
{
	public static DependencyProperty ControlTypeProperty { get; } = DependencyProperty.RegisterAttached(
		"ControlType", typeof(AutomationControlType), typeof(CommandBarFlyoutCommandBarAutomationProperties),
		new PropertyMetadata(AutomationControlType.Button));

	public static AutomationControlType GetControlType(UIElement element) =>
		(AutomationControlType)(element ?? throw new ArgumentNullException(nameof(element)))
			.GetValue(ControlTypeProperty);

	public static void SetControlType(UIElement element, AutomationControlType value) =>
		(element ?? throw new ArgumentNullException(nameof(element))).SetValue(ControlTypeProperty, value);
}

/// <summary>
/// Chooses a background brush for a jump list item from whether it is enabled: <see cref="Enabled"/> for a true value,
/// <see cref="Disabled"/> otherwise (also for no value). The conversion cannot be reversed.
/// </summary>
public sealed class JumpListItemBackgroundConverter : DependencyObject, IValueConverter
{
	public JumpListItemBackgroundConverter()
	{
	}

	public static DependencyProperty DisabledProperty { get; } = DependencyProperty.Register(
		nameof(Disabled), typeof(Brush), typeof(JumpListItemBackgroundConverter), new PropertyMetadata(null!));

	public static DependencyProperty EnabledProperty { get; } = DependencyProperty.Register(
		nameof(Enabled), typeof(Brush), typeof(JumpListItemBackgroundConverter), new PropertyMetadata(null!));

	public Brush Disabled
	{
		get => (Brush)GetValue(DisabledProperty);
		set => SetValue(DisabledProperty, value);
	}

	public Brush Enabled
	{
		get => (Brush)GetValue(EnabledProperty);
		set => SetValue(EnabledProperty, value);
	}

	public object Convert(object value, Type targetType, object parameter, string language) =>
		value is true ? Enabled : Disabled;

	public object ConvertBack(object value, Type targetType, object parameter, string language) =>
		throw new NotSupportedException("A jump list brush cannot be converted back.");
}

/// <summary>Like <see cref="JumpListItemBackgroundConverter"/>, for the foreground brush.</summary>
public sealed class JumpListItemForegroundConverter : DependencyObject, IValueConverter
{
	public JumpListItemForegroundConverter()
	{
	}

	public static DependencyProperty DisabledProperty { get; } = DependencyProperty.Register(
		nameof(Disabled), typeof(Brush), typeof(JumpListItemForegroundConverter), new PropertyMetadata(null!));

	public static DependencyProperty EnabledProperty { get; } = DependencyProperty.Register(
		nameof(Enabled), typeof(Brush), typeof(JumpListItemForegroundConverter), new PropertyMetadata(null!));

	public Brush Disabled
	{
		get => (Brush)GetValue(DisabledProperty);
		set => SetValue(DisabledProperty, value);
	}

	public Brush Enabled
	{
		get => (Brush)GetValue(EnabledProperty);
		set => SetValue(EnabledProperty, value);
	}

	public object Convert(object value, Type targetType, object parameter, string language) =>
		value is true ? Enabled : Disabled;

	public object ConvertBack(object value, Type targetType, object parameter, string language) =>
		throw new NotSupportedException("A jump list brush cannot be converted back.");
}
