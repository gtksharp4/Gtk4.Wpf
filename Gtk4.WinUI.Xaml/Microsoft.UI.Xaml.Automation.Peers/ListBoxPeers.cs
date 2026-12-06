using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Automation.Peers;

public class ListBoxAutomationPeer : SelectorAutomationPeer
{
	public ListBoxAutomationPeer(ListBox owner) : base(owner)
	{
	}

	protected override string GetClassNameCore() => nameof(ListBox);

	protected override ItemAutomationPeer OnCreateItemAutomationPeer(object item) =>
		new ListBoxItemDataAutomationPeer(item, this);
}

/// <summary>The peer of a list box item: it takes part in the list's selection (SelectionItem pattern).</summary>
public class ListBoxItemAutomationPeer : FrameworkElementAutomationPeer
{
	readonly NativeProviders.SelectorItemSelection _selection;

	public ListBoxItemAutomationPeer(ListBoxItem owner) : base(owner)
	{
		_selection = new NativeProviders.SelectorItemSelection(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

	protected override string GetClassNameCore() => nameof(ListBoxItem);

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.SelectionItem ? _selection : base.GetPatternCore(patternInterface);
}

public class FlipViewAutomationPeer : SelectorAutomationPeer
{
	public FlipViewAutomationPeer(FlipView owner) : base(owner)
	{
	}

	protected override string GetClassNameCore() => nameof(FlipView);

	protected override ItemAutomationPeer OnCreateItemAutomationPeer(object item) =>
		new FlipViewItemDataAutomationPeer(item, this);
}

public class FlipViewItemAutomationPeer : FrameworkElementAutomationPeer
{
	readonly NativeProviders.SelectorItemSelection _selection;

	public FlipViewItemAutomationPeer(FlipViewItem owner) : base(owner)
	{
		_selection = new NativeProviders.SelectorItemSelection(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

	protected override string GetClassNameCore() => nameof(FlipViewItem);

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.SelectionItem ? _selection : base.GetPatternCore(patternInterface);
}

/// <summary>A pivot: a tab control that selects one page and scrolls from page to page.</summary>
public sealed class PivotAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider, IScrollProvider
{
	readonly NativeProviders.PivotSelection _selection;
	readonly NativeProviders.PivotScroll _scroll;

	public PivotAutomationPeer(Pivot owner) : base(owner)
	{
		_selection = new NativeProviders.PivotSelection(owner);
		_scroll = new NativeProviders.PivotScroll(owner);
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Tab;

	protected override string GetClassNameCore() => nameof(Pivot);

	protected override ItemAutomationPeer OnCreateItemAutomationPeer(object item) =>
		new PivotItemDataAutomationPeer(item, this);

	public bool CanSelectMultiple => _selection.CanSelectMultiple;

	public bool IsSelectionRequired => _selection.IsSelectionRequired;

	public IRawElementProviderSimple[] GetSelection() => _selection.GetSelection();

	public double HorizontalScrollPercent => _scroll.HorizontalScrollPercent;

	public double HorizontalViewSize => _scroll.HorizontalViewSize;

	public bool HorizontallyScrollable => _scroll.HorizontallyScrollable;

	public double VerticalScrollPercent => _scroll.VerticalScrollPercent;

	public double VerticalViewSize => _scroll.VerticalViewSize;

	public bool VerticallyScrollable => _scroll.VerticallyScrollable;

	public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount) =>
		_scroll.Scroll(horizontalAmount, verticalAmount);

	public void SetScrollPercent(double horizontalPercent, double verticalPercent) =>
		_scroll.SetScrollPercent(horizontalPercent, verticalPercent);

	protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
	{
		PatternInterface.Selection or PatternInterface.Scroll => this,
		_ => base.GetPatternCore(patternInterface),
	};

	internal override string ContentName() => PeerText.Of(((Pivot)Owner).Title);
}

/// <summary>
/// The peer of a pivot page. Beyond WinUI, whose page peer has no patterns, it supports SelectionItem so that a
/// client that finds the page in the tree can select it (WinUI offers that through the data peer of the page).
/// </summary>
public sealed class PivotItemAutomationPeer : FrameworkElementAutomationPeer
{
	readonly NativeProviders.PivotPageSelection _selection;

	public PivotItemAutomationPeer(PivotItem owner) : base(owner)
	{
		_selection = new NativeProviders.PivotPageSelection(owner);
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.SelectionItem ? _selection : base.GetPatternCore(patternInterface);

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TabItem;

	protected override string GetClassNameCore() => nameof(PivotItem);

	internal override string ContentName() => PeerText.Of(((PivotItem)Owner).Header);
}
