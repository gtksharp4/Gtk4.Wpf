using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Automation.Peers;

public class ItemsControlAutomationPeer : FrameworkElementAutomationPeer
{
	public ItemsControlAutomationPeer(ItemsControl owner) : base(owner)
	{
	}
}

public class SelectorAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider
{
	public SelectorAutomationPeer(Selector owner) : base(owner)
	{
	}

	public bool CanSelectMultiple => Provider<ISelectionProvider>(PatternInterface.Selection).CanSelectMultiple;

	public bool IsSelectionRequired => Provider<ISelectionProvider>(PatternInterface.Selection).IsSelectionRequired;

	public IRawElementProviderSimple[] GetSelection() =>
		Provider<ISelectionProvider>(PatternInterface.Selection).GetSelection();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Selection
			? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class ListViewBaseAutomationPeer : SelectorAutomationPeer
{
	public ListViewBaseAutomationPeer(ListViewBase owner) : base(owner)
	{
	}
}

public class ListViewAutomationPeer : ListViewBaseAutomationPeer
{
	public ListViewAutomationPeer(ListView owner) : base(owner)
	{
	}
}

/// <summary>The peer of a list item: it takes part in the list's selection (SelectionItem pattern).</summary>
public class ListViewItemAutomationPeer : FrameworkElementAutomationPeer
{
	public ListViewItemAutomationPeer(ListViewItem owner) : base(owner)
	{
	}
}

public class ComboBoxItemAutomationPeer : FrameworkElementAutomationPeer
{
	public ComboBoxItemAutomationPeer(ComboBoxItem owner) : base(owner)
	{
	}
}

public class ComboBoxAutomationPeer : SelectorAutomationPeer, IValueProvider, IExpandCollapseProvider
{
	public ComboBoxAutomationPeer(ComboBox owner) : base(owner)
	{
	}

	public ExpandCollapseState ExpandCollapseState =>
		Provider<IExpandCollapseProvider>(PatternInterface.ExpandCollapse).ExpandCollapseState;

	public bool IsReadOnly => Provider<IValueProvider>(PatternInterface.Value).IsReadOnly;

	public string Value => Provider<IValueProvider>(PatternInterface.Value).Value;

	public void Collapse() => Provider<IExpandCollapseProvider>(PatternInterface.ExpandCollapse).Collapse();

	public void Expand() => Provider<IExpandCollapseProvider>(PatternInterface.ExpandCollapse).Expand();

	public void SetValue(string value) => Provider<IValueProvider>(PatternInterface.Value).SetValue(value);

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface is PatternInterface.Value or PatternInterface.ExpandCollapse
			? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}

public class NavigationViewAutomationPeer : FrameworkElementAutomationPeer
{
	public NavigationViewAutomationPeer(NavigationView owner) : base(owner)
	{
	}
}

public class NavigationViewItemAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider
{
	public NavigationViewItemAutomationPeer(NavigationViewItem owner) : base(owner)
	{
	}

	public ExpandCollapseState ExpandCollapseState =>
		Provider<IExpandCollapseProvider>(PatternInterface.ExpandCollapse).ExpandCollapseState;

	public void Collapse() => Provider<IExpandCollapseProvider>(PatternInterface.ExpandCollapse).Collapse();

	public void Expand() => Provider<IExpandCollapseProvider>(PatternInterface.ExpandCollapse).Expand();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ExpandCollapse
			? SelfIfSupported(patternInterface) : base.GetPatternCore(patternInterface);
}
