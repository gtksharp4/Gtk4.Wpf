using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Automation.Provider;

namespace Microsoft.UI.Xaml.Automation.Peers;

public partial class ItemsControlAutomationPeer : FrameworkElementAutomationPeer
{
	public ItemsControlAutomationPeer(ItemsControl owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
}

public partial class SelectorAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider
{
	readonly NativeProviders.SelectorSelection _selection;

	public SelectorAutomationPeer(Selector owner) : base(owner)
	{
		_selection = new NativeProviders.SelectorSelection(owner);
		owner.SelectionChanged += OnSelectionChanged;
	}

	public bool CanSelectMultiple => _selection.CanSelectMultiple;

	public bool IsSelectionRequired => _selection.IsSelectionRequired;

	public IRawElementProviderSimple[] GetSelection() => _selection.GetSelection();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Selection ? this : base.GetPatternCore(patternInterface);

	// The items' peers tell a listening client what was selected or deselected.
	void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		var selector = (Selector)Owner;
		var selected = _selection.CanSelectMultiple
			? AutomationEvents.SelectionItemPatternOnElementAddedToSelection
			: AutomationEvents.SelectionItemPatternOnElementSelected;
		Raise(selector, e.RemovedItems, AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
		Raise(selector, e.AddedItems, selected);
	}

	static void Raise(Selector selector, global::System.Collections.Generic.IList<object> items, AutomationEvents raised)
	{
		if (!ListenerExists(raised))
			return;
		foreach (var item in items)
			if (item != null && selector.ContainerFromItem(item) is UIElement container
				&& CreatePeerForElement(container) is { } peer)
				peer.RaiseAutomationEvent(raised);
	}
}

public partial class ListViewBaseAutomationPeer : SelectorAutomationPeer
{
	public ListViewBaseAutomationPeer(ListViewBase owner) : base(owner)
	{
	}
}

public partial class ListViewAutomationPeer : ListViewBaseAutomationPeer
{
	public ListViewAutomationPeer(ListView owner) : base(owner)
	{
	}
}

/// <summary>The peer of a list item: it takes part in the list's selection (SelectionItem pattern).</summary>
public class ListViewItemAutomationPeer : FrameworkElementAutomationPeer
{
	readonly NativeProviders.SelectorItemSelection _selection;
	readonly NativeProviders.ListItemInvoke _invoke;

	public ListViewItemAutomationPeer(ListViewItem owner) : base(owner)
	{
		_selection = new NativeProviders.SelectorItemSelection(owner);
		_invoke = new NativeProviders.ListItemInvoke(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

	protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
	{
		PatternInterface.SelectionItem => _selection,
		PatternInterface.Invoke when _invoke.IsAvailable => _invoke,
		PatternInterface.ScrollItem => _invoke,
		_ => base.GetPatternCore(patternInterface),
	};
}

public class ComboBoxItemAutomationPeer : FrameworkElementAutomationPeer
{
	readonly NativeProviders.SelectorItemSelection _selection;

	public ComboBoxItemAutomationPeer(ComboBoxItem owner) : base(owner)
	{
		_selection = new NativeProviders.SelectorItemSelection(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.SelectionItem ? _selection : base.GetPatternCore(patternInterface);
}

public partial class ComboBoxAutomationPeer : SelectorAutomationPeer, IValueProvider, IExpandCollapseProvider
{
	readonly NativeProviders.ComboBoxValue _value;
	readonly NativeProviders.ComboBoxExpand _expand;

	public ComboBoxAutomationPeer(ComboBox owner) : base(owner)
	{
		_value = new NativeProviders.ComboBoxValue(owner);
		_expand = new NativeProviders.ComboBoxExpand(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

	public ExpandCollapseState ExpandCollapseState => _expand.ExpandCollapseState;

	public bool IsReadOnly => _value.IsReadOnly;

	public string Value => _value.Value;

	public void Collapse() => _expand.Collapse();

	public void Expand() => _expand.Expand();

	public void SetValue(string value) => _value.SetValue(value);

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface is PatternInterface.Value or PatternInterface.ExpandCollapse
			|| (patternInterface == PatternInterface.Window && ((ComboBox)Owner).IsDropDownOpen)
			? this : base.GetPatternCore(patternInterface);
}

public class NavigationViewAutomationPeer : FrameworkElementAutomationPeer
{
	public NavigationViewAutomationPeer(NavigationView owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;
}

public class NavigationViewItemAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider
{
	readonly NativeProviders.NavigationItemExpand _expand;
	readonly NativeProviders.NavigationItemSelection _selection;

	public NavigationViewItemAutomationPeer(NavigationViewItem owner) : base(owner)
	{
		_expand = new NativeProviders.NavigationItemExpand(owner);
		_selection = new NativeProviders.NavigationItemSelection(owner);
	}

	/// <summary>A tab item in the top navigation, a list item otherwise, as in WinUI.</summary>
	protected override AutomationControlType GetAutomationControlTypeCore() =>
		((NavigationViewItem)Owner).Owner?.PaneDisplayMode == NavigationViewPaneDisplayMode.Top
			? AutomationControlType.TabItem : AutomationControlType.ListItem;

	public ExpandCollapseState ExpandCollapseState => _expand.ExpandCollapseState;

	public void Collapse() => _expand.Collapse();

	public void Expand() => _expand.Expand();

	protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
	{
		PatternInterface.ExpandCollapse => this,
		PatternInterface.SelectionItem => _selection,
		PatternInterface.Invoke => _selection,
		_ => base.GetPatternCore(patternInterface),
	};
}
