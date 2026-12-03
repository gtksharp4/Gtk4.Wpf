using System;
using WpfPeers = System.Windows.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>The automation peer of a <see cref="FrameworkElement"/>; the base of every control's peer.</summary>
public class FrameworkElementAutomationPeer : AutomationPeer
{
	WpfPeers.AutomationPeer? _engine;

	public FrameworkElementAutomationPeer(FrameworkElement owner)
	{
		Owner = owner ?? throw new ArgumentNullException(nameof(owner));
	}

	public UIElement Owner { get; }

	/// <summary>The peer already created for <paramref name="element"/>, or <c>null</c>.</summary>
	public static AutomationPeer FromElement(UIElement element) => element?.ExistingWinUIPeer!;

	/// <summary>The peer of <paramref name="element"/>, created on first use; <c>null</c> when it has none.</summary>
	public static AutomationPeer CreatePeerForElement(UIElement element) => element?.WinUIPeer!;

	internal override WpfPeers.AutomationPeer? Engine => _engine ??= ResolveEngine();

	// A built-in peer reads the element's own engine peer. A user's peer gets a separate default one, so that what
	// the user's overrides leave alone still behaves like the control, and the bridge is the element's tree node.
	WpfPeers.AutomationPeer ResolveEngine()
	{
		var element = Owner.Peer;
		if (IsBuiltIn)
			return element.GetAutomationPeer() ?? new WpfPeers.FrameworkElementAutomationPeer(element);
		var engine = element.CreateDefaultAutomationPeer() ?? new WpfPeers.FrameworkElementAutomationPeer(element);
		if (Bridge != null)
			engine.EventsSource = Bridge;
		return engine;
	}
}
