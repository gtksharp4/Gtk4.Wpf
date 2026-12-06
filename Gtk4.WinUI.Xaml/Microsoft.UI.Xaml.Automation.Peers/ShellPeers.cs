using System;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Automation.Peers;

public partial class GridViewAutomationPeer : ListViewBaseAutomationPeer
{
	public GridViewAutomationPeer(GridView owner) : base(owner)
	{
	}
}

/// <summary>The peer of a grid item: it takes part in the grid's selection (SelectionItem pattern).</summary>
public class GridViewItemAutomationPeer : FrameworkElementAutomationPeer
{
	readonly NativeProviders.SelectorItemSelection _selection;
	readonly NativeProviders.ListItemInvoke _invoke;

	public GridViewItemAutomationPeer(GridViewItem owner) : base(owner)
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

/// <summary>The tab strip: a selection of tab items.</summary>
public class TabViewAutomationPeer : FrameworkElementAutomationPeer
{
	readonly NativeProviders.TabViewSelection _selection;

	public TabViewAutomationPeer(TabView owner) : base(owner)
	{
		_selection = new NativeProviders.TabViewSelection(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Tab;


	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Selection ? _selection : base.GetPatternCore(patternInterface);
}

public class TabViewItemAutomationPeer : ListViewItemAutomationPeer
{
	readonly NativeProviders.TabItemSelection _selection;

	public TabViewItemAutomationPeer(TabViewItem owner) : base(owner)
	{
		_selection = new NativeProviders.TabItemSelection(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TabItem;

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.SelectionItem ? _selection : base.GetPatternCore(patternInterface);

	internal override string ContentName() => PeerText.Of(((TabViewItem)Owner).Header);
}

public class TreeViewItemAutomationPeer : ListViewItemAutomationPeer, IExpandCollapseProvider
{
	readonly NativeProviders.TreeItemExpand _expand;
	readonly NativeProviders.TreeItemSelection _selection;

	public TreeViewItemAutomationPeer(TreeViewItem owner) : base(owner)
	{
		_expand = new NativeProviders.TreeItemExpand(owner);
		_selection = new NativeProviders.TreeItemSelection(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TreeItem;

	public ExpandCollapseState ExpandCollapseState => _expand.ExpandCollapseState;

	public void Collapse() => _expand.Collapse();

	public void Expand() => _expand.Expand();

	protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
	{
		PatternInterface.ExpandCollapse => this,
		PatternInterface.SelectionItem => _selection,
		_ => base.GetPatternCore(patternInterface),
	};
}

public class MenuBarAutomationPeer : FrameworkElementAutomationPeer
{
	public MenuBarAutomationPeer(MenuBar owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.MenuBar;
}

/// <summary>A menu of the bar: invoking or expanding it opens its flyout.</summary>
public class MenuBarItemAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider, IExpandCollapseProvider
{
	readonly NativeProviders.MenuBarItemExpand _expand;

	public MenuBarItemAutomationPeer(MenuBarItem owner) : base(owner)
	{
		_expand = new NativeProviders.MenuBarItemExpand(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.MenuItem;

	public ExpandCollapseState ExpandCollapseState => _expand.ExpandCollapseState;

	public void Collapse() => _expand.Collapse();

	public void Expand() => _expand.Expand();

	public void Invoke() => _expand.Expand();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface is PatternInterface.Invoke or PatternInterface.ExpandCollapse
			? this : base.GetPatternCore(patternInterface);

	internal override string ContentName() => ((MenuBarItem)Owner).Title ?? string.Empty;
}
