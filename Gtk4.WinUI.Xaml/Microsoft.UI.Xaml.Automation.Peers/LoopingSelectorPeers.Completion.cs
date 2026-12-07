using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Automation.Peers;

public sealed partial class LoopingSelectorAutomationPeer : IItemContainerProvider
{
	/// <summary>
	/// The first item after <paramref name="startAfter"/> whose data peer has <paramref name="value"/> for the
	/// property; the items are the column's items, whether or not a row shows them.
	/// </summary>
	public IRawElementProviderSimple FindItemByProperty(IRawElementProviderSimple startAfter,
		AutomationProperty automationProperty, object value)
	{
		var peers = new List<AutomationPeer>();
		var items = Selector.Items;
		for (int i = 0; items != null && i < items.Count; i++)
			peers.Add(new LoopingSelectorItemDataAutomationPeer(this, items[i], i));
		return PeerItemContainer.Find(peers, p => p is LoopingSelectorItemAutomationPeer { Owner: LoopingSelectorItem { ItemIndex: >= 0 } row }
				? row.ItemIndex
				: (p as LoopingSelectorItemDataAutomationPeer)?.Index, startAfter,
			automationProperty, value)!;
	}
}

/// <summary>
/// The peer of an item of a picker column by its data, whether or not a row shows it now. Its name is the item's text;
/// <see cref="Realize"/> brings the item to the middle row (selecting it, as scrolling a looping column does).
/// </summary>
public sealed class LoopingSelectorItemDataAutomationPeer : AutomationPeer, IVirtualizedItemProvider
{
	readonly LoopingSelectorAutomationPeer _parent;
	readonly object _item;

	internal LoopingSelectorItemDataAutomationPeer(LoopingSelectorAutomationPeer parent, object item, int index)
	{
		_parent = parent;
		_item = item;
		Index = index;
		SetParent(parent);
	}

	internal int Index { get; }

	LoopingSelector Selector => (LoopingSelector)_parent.Owner;

	/// <summary>The row that shows the item now, or null.</summary>
	LoopingSelectorItem? Row
	{
		get
		{
			foreach (var row in Selector.Rows)
				if (row.ItemIndex == Index)
					return row;
			return null;
		}
	}

	/// <summary>Moves the column so that the item is in the middle row, which selects it.</summary>
	public void Realize()
	{
		NativeProviders.RequireEnabled(Selector);
		Selector.SelectedIndex = Index;
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

	protected override string GetClassNameCore() => nameof(LoopingSelectorItem);

	protected override string GetNameCore() =>
		Row is { } row && FrameworkElementAutomationPeer.CreatePeerForElement(row)?.GetName() is { Length: > 0 } name
			? name : PeerText.Of(_item) is { Length: > 0 } text ? text : _item.ToString() ?? string.Empty;

	protected override bool IsEnabledCore() => Selector.IsEnabled;

	protected override bool IsOffscreenCore() => Row == null;

	protected override bool IsKeyboardFocusableCore() => false;

	protected override bool HasKeyboardFocusCore() => false;

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.VirtualizedItem ? this : null;
}
