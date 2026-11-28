using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>The automation peer of a <see cref="GridViewColumnHeader"/>.</summary>
public class GridViewColumnHeaderAutomationPeer : ButtonBaseAutomationPeer, IInvokeProvider
{
	public GridViewColumnHeaderAutomationPeer(GridViewColumnHeader owner) : base(owner) { }

	public override object? GetPattern(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Invoke ? this : base.GetPattern(patternInterface);

	protected override string GetClassNameCore() => "GridViewColumnHeader";

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.HeaderItem;

	void IInvokeProvider.Invoke()
	{
		if (!IsEnabled()) throw new ElementNotEnabledException();
		var owner = (GridViewColumnHeader)Owner;
		Dispatcher.BeginInvoke(owner.AutomationClick);
	}
}
