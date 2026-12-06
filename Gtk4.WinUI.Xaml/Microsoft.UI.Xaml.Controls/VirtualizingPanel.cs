using System;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The base of the panels that realize containers only for the items in view. The panel works for the
/// <see cref="ItemsControl"/> it is the <c>ItemsPanel</c> of: it asks the control's
/// <see cref="Controls.ItemContainerGenerator"/> for the containers of the visible items and releases the others. A
/// panel used outside an items control, or in a control that shows groups, lays its children out without virtualizing.
/// </summary>
public class VirtualizingPanel : Panel
{
	ItemsControl? _owner;

	internal VirtualizingPanel()
	{
	}

	/// <summary>The generator of the items control this panel lays out, or null while it is not an items panel.</summary>
	public ItemContainerGenerator ItemContainerGenerator => _owner?.ItemContainerGenerator!;

	internal ItemsControl? Owner => _owner;

	protected void AddInternalChild(UIElement child) => Children.Add(child);

	protected void InsertInternalChild(int index, UIElement child) => Children.Insert(index, child);

	protected void RemoveInternalChildRange(int index, int range)
	{
		for (int i = 0; i < range; i++)
			Children.RemoveAt(index);
	}

	/// <summary>Called when the items of the control changed, after the generator reported it.</summary>
	protected virtual void OnItemsChanged(object sender, ItemsChangedEventArgs args)
	{
	}

	/// <summary>Called when the control releases every container (its items were reset).</summary>
	protected virtual void OnClearChildren()
	{
	}

	/// <summary>Scrolls so that the item at <paramref name="index"/> is realized and in view.</summary>
	protected virtual void BringIndexIntoView(int index) => BringIndexIntoViewCore(index);

	internal void AttachOwner(ItemsControl owner)
	{
		if (!ReferenceEquals(_owner, owner))
		{
			DetachOwner();
			_owner = owner;
			owner.ItemContainerGenerator.ItemsChanged += OnGeneratorChanged;
		}
		OnOwnerAttached();
	}

	internal void DetachOwner()
	{
		if (_owner == null)
			return;
		_owner.ItemContainerGenerator.ItemsChanged -= OnGeneratorChanged;
		_owner = null;
		OnClearChildren();
		OnOwnerDetached();
	}

	void OnGeneratorChanged(object sender, ItemsChangedEventArgs e)
	{
		OnItemsChanged(sender, e);
		OnStructureChanged(e);
	}

	internal virtual void OnOwnerAttached()
	{
	}

	internal virtual void OnOwnerDetached()
	{
	}

	internal virtual void OnStructureChanged(ItemsChangedEventArgs e)
	{
	}

	internal virtual void BringIndexIntoViewCore(int index)
	{
	}

	/// <summary>True when a CleanUpVirtualizedItem handler cancelled the release of the container.</summary>
	internal virtual bool RaiseCleanUp(object item, UIElement container) => false;
}
