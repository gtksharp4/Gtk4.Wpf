using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using WpfPeers = System.Windows.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation.Peers;

public partial class AutomationPeer
{
	/// <summary>
	/// Opens the context menu of the element as a keyboard request does: <c>ContextRequested</c> is raised, and when no
	/// handler handles it the <c>ContextFlyout</c> is shown at the element. A peer with no element, or an element with no
	/// context flyout, shows nothing.
	/// </summary>
	public void ShowContextMenu() => ShowContextMenuCore();

	/// <summary>
	/// Opens the context menu: raises <c>ContextRequested</c> on the element and its ancestors, then, when no handler
	/// handled it, shows the element's <c>ContextFlyout</c> at the element.
	/// </summary>
	protected virtual void ShowContextMenuCore()
	{
		if (this is FrameworkElementAutomationPeer { Owner: FrameworkElement owner }
			&& !owner.RaiseContextRequestedFromAutomation() && owner.ContextFlyout is { } flyout)
			flyout.ShowAt(owner);
	}

	/// <summary>
	/// Tells listening clients that the text of an editor changed through autocorrect or composition. The engine's
	/// text-changed event has no payload, so <paramref name="automationTextEditChangeType"/> and
	/// <paramref name="changedData"/> are checked but not carried to clients.
	/// </summary>
	public void RaiseTextEditTextChangedEvent(
		AutomationTextEditChangeType automationTextEditChangeType, IReadOnlyList<string> changedData)
	{
		if (!Enum.IsDefined(typeof(AutomationTextEditChangeType), automationTextEditChangeType))
			throw new ArgumentOutOfRangeException(nameof(automationTextEditChangeType));
		if (changedData == null) throw new ArgumentNullException(nameof(changedData));
		EngineOrBridge?.RaiseAutomationEvent(WpfPeers.AutomationEvents.TextPatternOnTextChanged);
	}
}

/// <summary>
/// The Window pattern of a popup-like control (a combo box's drop-down, an app bar). Neither can be maximized,
/// minimized or made modal, so those answer false and <c>SetVisualState</c> keeps the control as it is.
/// </summary>
static class PopupWindowPattern
{
	public static WindowInteractionState InteractionState(Control owner) =>
		owner.IsEnabled ? WindowInteractionState.ReadyForUserInteraction : WindowInteractionState.BlockedByModalWindow;

	/// <summary>The thread that answers is the UI thread of the control, which is idle while it answers.</summary>
	public static bool WaitForInputIdle(int milliseconds) =>
		milliseconds >= 0 ? true : throw new ArgumentOutOfRangeException(nameof(milliseconds));
}

public partial class ComboBoxAutomationPeer : Provider.IWindowProvider
{
	ComboBox Combo => (ComboBox)Owner;

	public WindowInteractionState InteractionState => PopupWindowPattern.InteractionState(Combo);

	/// <summary>False: a combo box is not a modal window.</summary>
	public bool IsModal => false;

	/// <summary>Whether the drop-down is open, as the topmost thing on the screen.</summary>
	public bool IsTopmost => Combo.IsDropDownOpen;

	public bool Maximizable => false;

	public bool Minimizable => false;

	public WindowVisualState VisualState => WindowVisualState.Normal;

	/// <summary>Closes the drop-down.</summary>
	public void Close() => Collapse();

	/// <summary>Accepted and ignored: the drop-down is always in its normal state.</summary>
	public void SetVisualState(WindowVisualState state)
	{
	}

	public bool WaitForInputIdle(int milliseconds) => PopupWindowPattern.WaitForInputIdle(milliseconds);
}

public partial class AppBarAutomationPeer : Provider.IWindowProvider
{
	AppBar Bar => (AppBar)Owner;

	public WindowInteractionState InteractionState => PopupWindowPattern.InteractionState(Bar);

	/// <summary>False: an app bar is not a modal window.</summary>
	public bool IsModal => false;

	/// <summary>Whether the bar is open, as the topmost thing at its edge.</summary>
	public bool IsTopmost => Bar.IsOpen;

	public bool Maximizable => false;

	public bool Minimizable => false;

	public WindowVisualState VisualState => WindowVisualState.Normal;

	/// <summary>Accepted and ignored: the bar is always in its normal state.</summary>
	public void SetVisualState(WindowVisualState state)
	{
	}

	public bool WaitForInputIdle(int milliseconds) => PopupWindowPattern.WaitForInputIdle(milliseconds);
}

public partial class ItemsControlAutomationPeer : Provider.IItemContainerProvider
{
	/// <summary>
	/// The first item after <paramref name="startAfter"/> whose peer has <paramref name="value"/> for the property,
	/// found among the items whether or not they have a container; null when there is none.
	/// </summary>
	public Provider.IRawElementProviderSimple FindItemByProperty(Provider.IRawElementProviderSimple startAfter,
		AutomationProperty automationProperty, object value)
	{
		var list = (ItemsControl)Owner;
		var peers = new List<AutomationPeer>();
		for (int i = 0; i < list.Items.Count; i++)
		{
			if (list.Items[i] == null)
				continue;
			var item = CreateItemAutomationPeer(list.Items[i]);
			FoundIndex.Set(item, i);
			peers.Add(item);
		}
		return PeerItemContainer.Find(peers, p => FoundIndex.Of(p, list), startAfter,
			automationProperty, value)!;
	}
}

public partial class ListViewBaseAutomationPeer : Provider.IDropTargetProvider
{
	/// <summary>Empty: the layer has no drag and drop, so no drop is ever offered to the list.</summary>
	public string DropEffect => string.Empty;

	/// <summary>Empty, as <see cref="DropEffect"/>.</summary>
	public string[] DropEffects => Array.Empty<string>();
}

public partial class ItemsControlAutomationPeer
{
	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ItemContainer ? this : base.GetPatternCore(patternInterface);
}
