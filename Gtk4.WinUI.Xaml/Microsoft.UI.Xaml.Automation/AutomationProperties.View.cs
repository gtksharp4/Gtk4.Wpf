using System;
using Microsoft.UI.Xaml.Automation.Peers;
using WpfAutomation = System.Windows.Automation;

namespace Microsoft.UI.Xaml.Automation;

public sealed partial class AutomationProperties
{
	/// <summary>
	/// How much of the accessibility tree the element is in: <see cref="Peers.AccessibilityView.Raw"/> hides it
	/// from the control and content views, <see cref="Peers.AccessibilityView.Control"/> from the content view.
	/// </summary>
	public static DependencyProperty AccessibilityViewProperty { get; } = DependencyProperty.RegisterAttached(
		"AccessibilityView", typeof(AccessibilityView), typeof(AutomationProperties),
		new PropertyMetadata(AccessibilityView.Content, (d, e) =>
			Apply(d, peer => WpfAutomation.AutomationProperties.SetAccessibilityView(peer, (int)(AccessibilityView)e.NewValue))));

	public static DependencyProperty LiveSettingProperty { get; } = DependencyProperty.RegisterAttached(
		"LiveSetting", typeof(AutomationLiveSetting), typeof(AutomationProperties),
		new PropertyMetadata(AutomationLiveSetting.Off, (d, e) =>
			Apply(d, peer => WpfAutomation.AutomationProperties.SetLiveSetting(
				peer, (WpfAutomation.AutomationLiveSetting)(int)(AutomationLiveSetting)e.NewValue))));

	public static AccessibilityView GetAccessibilityView(DependencyObject element) =>
		(AccessibilityView)Require(element).GetValue(AccessibilityViewProperty);

	public static void SetAccessibilityView(DependencyObject element, AccessibilityView value) =>
		Require(element).SetValue(AccessibilityViewProperty, value);

	public static AutomationLiveSetting GetLiveSetting(DependencyObject element) =>
		(AutomationLiveSetting)Require(element).GetValue(LiveSettingProperty);

	public static void SetLiveSetting(DependencyObject element, AutomationLiveSetting value) =>
		Require(element).SetValue(LiveSettingProperty, value);
}
