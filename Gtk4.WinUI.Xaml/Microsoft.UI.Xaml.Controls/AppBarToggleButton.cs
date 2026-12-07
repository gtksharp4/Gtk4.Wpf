using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A toggle command of a command bar: like an AppBarButton, with a checked state shown as a subtle fill in the bar and
/// a check mark in the icon column of the overflow row. Template settings are not implemented.
/// </summary>
public partial class AppBarToggleButton : ToggleButton, ICommandBarElement
#if GTK4_UWP
	, ICommandBarElement2
#endif
{
	public AppBarToggleButton()
	{
		Rebuild();
	}

	public static DependencyProperty LabelProperty { get; } = DependencyProperty.Register(
		nameof(Label), typeof(string), typeof(AppBarToggleButton), new PropertyMetadata(string.Empty));

	public static DependencyProperty IconProperty { get; } = DependencyProperty.Register(
		nameof(Icon), typeof(IconElement), typeof(AppBarToggleButton), new PropertyMetadata(null!));

	public static DependencyProperty LabelPositionProperty { get; } = DependencyProperty.Register(
		nameof(LabelPosition), typeof(CommandBarLabelPosition), typeof(AppBarToggleButton),
		new PropertyMetadata(CommandBarLabelPosition.Default));

	public static DependencyProperty IsCompactProperty { get; } = DependencyProperty.Register(
		nameof(IsCompact), typeof(bool), typeof(AppBarToggleButton), new PropertyMetadata(false));

	public static DependencyProperty IsInOverflowProperty { get; } = DependencyProperty.Register(
		nameof(IsInOverflow), typeof(bool), typeof(AppBarToggleButton), new PropertyMetadata(false));

	public static DependencyProperty DynamicOverflowOrderProperty { get; } = DependencyProperty.Register(
		nameof(DynamicOverflowOrder), typeof(int), typeof(AppBarToggleButton), new PropertyMetadata(0));

	public static DependencyProperty KeyboardAcceleratorTextOverrideProperty { get; } = DependencyProperty.Register(
		nameof(KeyboardAcceleratorTextOverride), typeof(string), typeof(AppBarToggleButton),
		new PropertyMetadata(string.Empty));

	public string Label
	{
		get => (string)GetValue(LabelProperty);
		set => SetValue(LabelProperty, value);
	}

	public IconElement Icon
	{
		get => (IconElement)GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	public CommandBarLabelPosition LabelPosition
	{
		get => (CommandBarLabelPosition)GetValue(LabelPositionProperty);
		set => SetValue(LabelPositionProperty, value);
	}

	public bool IsCompact
	{
		get => (bool)GetValue(IsCompactProperty);
		set => SetValue(IsCompactProperty, value);
	}

	public bool IsInOverflow => (bool)GetValue(IsInOverflowProperty);

	public int DynamicOverflowOrder
	{
		get => (int)GetValue(DynamicOverflowOrderProperty);
		set => SetValue(DynamicOverflowOrderProperty, value);
	}

	public string KeyboardAcceleratorTextOverride
	{
		get => (string)GetValue(KeyboardAcceleratorTextOverrideProperty);
		set => SetValue(KeyboardAcceleratorTextOverrideProperty, value);
	}

	internal CommandBarDefaultLabelPosition BarLabelPosition { get; set; } = CommandBarDefaultLabelPosition.Bottom;


	bool LabelVisible =>
		AppBarCommandLayout.LabelVisible(Label, IsCompact, LabelPosition, BarLabelPosition);

	internal void SetInOverflow(bool value)
	{
		SetValue(IsInOverflowProperty, value);
		Rebuild();
	}


	internal void Rebuild() => AppBarCommandLayout.Rebuild(
		this, Label, Icon, IsCompact, IsInOverflow, LabelVisible, BarLabelPosition, KeyboardAcceleratorTextOverride,
		IsChecked);

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == LabelProperty || dp == IconProperty || dp == LabelPositionProperty || dp == IsCompactProperty
			|| dp == KeyboardAcceleratorTextOverrideProperty || dp == IsCheckedProperty)
			Rebuild();
	}

	internal override bool AffectsFluentLook(DependencyProperty dp) =>
		base.AffectsFluentLook(dp) || dp == IsCheckedProperty;

	internal override void ApplyFluentLook(ElementTheme theme)
	{
		if (!IsEnabled)
			ApplyLook(theme, "TextFillColorDisabledBrush", Transparent, Transparent);
		else
			ApplyLook(theme, "TextFillColorPrimaryBrush", IsChecked == true ? "SubtleFillColorSecondaryBrush" : Transparent,
				Transparent);
	}
}
