using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>The peer of a <see cref="PasswordBox"/>: an edit that reports itself as a password and shows no text.</summary>
public class PasswordBoxAutomationPeer : FrameworkElementAutomationPeer
{
	public PasswordBoxAutomationPeer(PasswordBox owner) : base(owner)
	{
	}

	internal override string ContentName() => PeerText.Of(((PasswordBox)Owner).Header);

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;

	protected override bool IsPasswordCore() => true;

	// The password is never offered to a client: a password box has no Value pattern.
	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Value ? null : base.GetPatternCore(patternInterface);
}

/// <summary>The peer of a <see cref="NumberBox"/>: a spinner with the RangeValue pattern over its value.</summary>
public class NumberBoxAutomationPeer : FrameworkElementAutomationPeer
{
	public NumberBoxAutomationPeer(NumberBox owner) : base(owner)
	{
	}

	internal override string ContentName() => PeerText.Of(((NumberBox)Owner).Header);

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Spinner;

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.RangeValue
			? new NativeProviders.NumberBoxRange((NumberBox)Owner)
			: base.GetPatternCore(patternInterface);
}
