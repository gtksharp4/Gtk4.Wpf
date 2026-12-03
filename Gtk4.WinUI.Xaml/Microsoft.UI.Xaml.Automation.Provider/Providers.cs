using Microsoft.UI.Xaml.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation.Provider;

/// <summary>
/// The handle of a peer as a UI Automation provider (a sealed class in the Windows App SDK projection, with no
/// members of its own). <see cref="AutomationPeer.ProviderFromPeer"/> makes one.
/// </summary>
public sealed class IRawElementProviderSimple : DependencyObject
{
	internal IRawElementProviderSimple(AutomationPeer peer)
	{
		Peer = peer;
	}

	internal AutomationPeer Peer { get; }
}

public interface IInvokeProvider
{
	void Invoke();
}

public interface IToggleProvider
{
	ToggleState ToggleState { get; }

	void Toggle();
}

public interface IValueProvider
{
	bool IsReadOnly { get; }

	string Value { get; }

	void SetValue(string value);
}

public interface IRangeValueProvider
{
	bool IsReadOnly { get; }

	double LargeChange { get; }

	double Maximum { get; }

	double Minimum { get; }

	double SmallChange { get; }

	double Value { get; }

	void SetValue(double value);
}

public interface ISelectionProvider
{
	bool CanSelectMultiple { get; }

	bool IsSelectionRequired { get; }

	IRawElementProviderSimple[] GetSelection();
}

public interface ISelectionItemProvider
{
	bool IsSelected { get; }

	IRawElementProviderSimple SelectionContainer { get; }

	void AddToSelection();

	void RemoveFromSelection();

	void Select();
}

public interface IExpandCollapseProvider
{
	ExpandCollapseState ExpandCollapseState { get; }

	void Collapse();

	void Expand();
}

public interface IScrollProvider
{
	double HorizontalScrollPercent { get; }

	double HorizontalViewSize { get; }

	bool HorizontallyScrollable { get; }

	double VerticalScrollPercent { get; }

	double VerticalViewSize { get; }

	bool VerticallyScrollable { get; }

	void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount);

	void SetScrollPercent(double horizontalPercent, double verticalPercent);
}

public interface IScrollItemProvider
{
	void ScrollIntoView();
}
