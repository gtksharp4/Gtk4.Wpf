using Microsoft.UI.Xaml.Automation.Peers;
using WpfAutomation = System.Windows.Automation;

namespace Microsoft.UI.Xaml.Automation;

public sealed partial class AutomationProperties
{
	/// <summary>The heading level screen readers announce for the element (mirrored to the engine's property).</summary>
	public static DependencyProperty HeadingLevelProperty { get; } = DependencyProperty.RegisterAttached(
		"HeadingLevel", typeof(AutomationHeadingLevel), typeof(AutomationProperties),
		new PropertyMetadata(AutomationHeadingLevel.None, (d, e) =>
			Apply(d, peer => WpfAutomation.AutomationProperties.SetHeadingLevel(
				peer, (WpfAutomation.Peers.AutomationHeadingLevel)(int)(AutomationHeadingLevel)e.NewValue))));

	public static AutomationHeadingLevel GetHeadingLevel(DependencyObject element) =>
		(AutomationHeadingLevel)Require(element).GetValue(HeadingLevelProperty);

	public static void SetHeadingLevel(DependencyObject element, AutomationHeadingLevel value) =>
		Require(element).SetValue(HeadingLevelProperty, value);
}
