using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

public class RadioButton : ToggleButton
{
	public RadioButton()
	{
		HorizontalContentAlignment = HorizontalAlignment.Left;
	}

	/// <summary>The group name; buttons with no name are grouped with their siblings under the same parent.</summary>
	public static DependencyProperty GroupNameProperty { get; } = DependencyProperty.Register(
		nameof(GroupName), typeof(string), typeof(RadioButton), new PropertyMetadata(string.Empty));

	public string GroupName
	{
		get => (string)GetValue(GroupNameProperty);
		set => SetValue(GroupNameProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new Wpf.Controls.RadioButton();

	/// <summary>A radio button only ever becomes checked by a click or an accelerator.</summary>
	internal override void Toggle() => IsChecked = true;

	// The check state lives in its own group, next to the common one.
	internal override string CommonStateName(string common) => common;

	internal override void UpdateExtraStates(bool useTransitions) =>
		VisualStateManager.GoToState(
			this, IsChecked == true ? "Checked" : IsChecked == null ? "Indeterminate" : "Unchecked", useTransitions);

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == GroupNameProperty)
			((Wpf.Controls.RadioButton)Peer).GroupName = (string?)value ?? string.Empty;
	}
}
