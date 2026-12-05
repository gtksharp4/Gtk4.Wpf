using System;
using WpfAutomation = System.Windows.Automation;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// Accessibility attributes for an element. Each is mirrored onto the element's presentation peer, where the
/// UI Automation layer and the GTK accessibility tree read it.
/// </summary>
public sealed partial class AutomationProperties
{
	AutomationProperties()
	{
	}

	public static DependencyProperty NameProperty { get; } = DependencyProperty.RegisterAttached(
		"Name", typeof(string), typeof(AutomationProperties), new PropertyMetadata(string.Empty,
			(d, e) => Apply(d, peer => WpfAutomation.AutomationProperties.SetName(peer, (string)e.NewValue))));

	public static DependencyProperty AutomationIdProperty { get; } = DependencyProperty.RegisterAttached(
		"AutomationId", typeof(string), typeof(AutomationProperties), new PropertyMetadata(string.Empty,
			(d, e) => Apply(d, peer => WpfAutomation.AutomationProperties.SetAutomationId(peer, (string)e.NewValue))));

	public static DependencyProperty HelpTextProperty { get; } = DependencyProperty.RegisterAttached(
		"HelpText", typeof(string), typeof(AutomationProperties), new PropertyMetadata(string.Empty,
			(d, e) => Apply(d, peer => WpfAutomation.AutomationProperties.SetHelpText(peer, (string)e.NewValue))));

	public static DependencyProperty LabeledByProperty { get; } = DependencyProperty.RegisterAttached(
		"LabeledBy", typeof(UIElement), typeof(AutomationProperties), new PropertyMetadata(null!,
			(d, e) => Apply(d, peer => WpfAutomation.AutomationProperties.SetLabeledBy(peer, (e.NewValue as UIElement)?.Peer))));

	public static string GetName(DependencyObject element) => (string)Require(element).GetValue(NameProperty);

	public static void SetName(DependencyObject element, string value) => Require(element).SetValue(NameProperty, value);

	public static string GetAutomationId(DependencyObject element) =>
		(string)Require(element).GetValue(AutomationIdProperty);

	public static void SetAutomationId(DependencyObject element, string value) =>
		Require(element).SetValue(AutomationIdProperty, value);

	public static string GetHelpText(DependencyObject element) => (string)Require(element).GetValue(HelpTextProperty);

	public static void SetHelpText(DependencyObject element, string value) =>
		Require(element).SetValue(HelpTextProperty, value);

	public static UIElement GetLabeledBy(DependencyObject element) =>
		(UIElement)Require(element).GetValue(LabeledByProperty);

	public static void SetLabeledBy(DependencyObject element, UIElement value) =>
		Require(element).SetValue(LabeledByProperty, value);

	static DependencyObject Require(DependencyObject element) =>
		element ?? throw new ArgumentNullException(nameof(element));

	static void Apply(DependencyObject d, Action<global::System.Windows.DependencyObject> apply)
	{
		if (d is UIElement element)
			apply(element.Peer);
	}
}
