using Microsoft.UI.Xaml.Automation.Peers;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The peer of a <see cref="TitleBar"/>: a control of type TitleBar, named after the bar's title.</summary>
public class TitleBarAutomationPeer : FrameworkElementAutomationPeer
{
	public TitleBarAutomationPeer(TitleBar owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TitleBar;

	protected override string GetClassNameCore() => nameof(TitleBar);
}
