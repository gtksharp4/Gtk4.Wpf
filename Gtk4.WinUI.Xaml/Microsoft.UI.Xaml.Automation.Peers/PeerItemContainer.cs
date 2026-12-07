using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using W = global::System.Windows.Automation.AutomationElementIdentifiers;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>
/// The search of <see cref="IItemContainerProvider.FindItemByProperty"/>: the first item after a start item whose peer
/// has the wanted value of an automation property.
/// </summary>
static class PeerItemContainer
{
	/// <summary>
	/// Walks <paramref name="items"/> (item peers in list order) and returns the provider of the first one after
	/// <paramref name="startAfter"/> that matches. A null property matches every item, so that the next item is
	/// returned; a null <paramref name="startAfter"/> starts at the first item.
	/// </summary>
	public static IRawElementProviderSimple? Find(IEnumerable<AutomationPeer> items,
		Func<AutomationPeer, object?> identity, IRawElementProviderSimple? startAfter,
		AutomationProperty? property, object? value)
	{
		object? after = startAfter == null ? null : identity(startAfter.Peer);
		bool started = startAfter == null;
		foreach (var peer in items)
		{
			if (!started)
			{
				started = Equals(identity(peer), after);
				continue;
			}
			if (property == null || Matches(peer, property, value))
				return new IRawElementProviderSimple(peer);
		}
		return null;
	}

	/// <summary>Whether the property of the peer has <paramref name="value"/>; false for a property a peer does not have.</summary>
	public static bool Matches(AutomationPeer peer, AutomationProperty property, object? value)
	{
		var p = property.Engine;

		object? actual;
		if (p == W.AutomationIdProperty) actual = peer.GetAutomationId();
		else if (p == W.NameProperty) actual = peer.GetName();
		else if (p == W.ClassNameProperty) actual = peer.GetClassName();
		else if (p == W.HelpTextProperty) actual = peer.GetHelpText();
		else if (p == W.ItemStatusProperty) actual = peer.GetItemStatus();
		else if (p == W.ItemTypeProperty) actual = peer.GetItemType();
		else if (p == W.AcceleratorKeyProperty) actual = peer.GetAcceleratorKey();
		else if (p == W.AccessKeyProperty) actual = peer.GetAccessKey();
		else if (p == W.LocalizedControlTypeProperty) actual = peer.GetLocalizedControlType();
		else if (p == W.IsEnabledProperty) actual = peer.IsEnabled();
		else if (p == W.IsOffscreenProperty) actual = peer.IsOffscreen();
		else if (p == W.IsContentElementProperty) actual = peer.IsContentElement();
		else if (p == W.IsControlElementProperty) actual = peer.IsControlElement();
		else if (p == W.IsKeyboardFocusableProperty) actual = peer.IsKeyboardFocusable();
		else if (p == W.HasKeyboardFocusProperty) actual = peer.HasKeyboardFocus();
		else if (p == W.IsPasswordProperty) actual = peer.IsPassword();
		else if (p == W.IsRequiredForFormProperty) actual = peer.IsRequiredForForm();
		else if (p == W.ControlTypeProperty)
			return value switch
			{
				AutomationControlType type => peer.GetAutomationControlType() == type,
				int id => (int)peer.GetAutomationControlType() == id,
				_ => false,
			};
		else if (p == W.OrientationProperty)
			return value switch
			{
				AutomationOrientation o => peer.GetOrientation() == o,
				int id => (int)peer.GetOrientation() == id,
				_ => false,
			};
		else
			return false;
		return Equals(actual, value);
	}
}

/// <summary>The position in its list of an item peer that a search made, so that equal items stay apart.</summary>
static class FoundIndex
{
	static readonly global::System.Runtime.CompilerServices.ConditionalWeakTable<AutomationPeer, object> _index =
		new global::System.Runtime.CompilerServices.ConditionalWeakTable<AutomationPeer, object>();

	public static void Set(AutomationPeer peer, int index) => _index.AddOrUpdate(peer, index);

	/// <summary>The recorded position, else the first position of the item in the list.</summary>
	public static int Of(AutomationPeer peer, ItemsControl list) =>
		_index.TryGetValue(peer, out var index) ? (int)index
			: peer is ItemAutomationPeer item ? list.Items.IndexOf(item.Item)
			: peer is FrameworkElementAutomationPeer { Owner: { } owner } ? list.IndexFromContainer(owner) : -1;
}
