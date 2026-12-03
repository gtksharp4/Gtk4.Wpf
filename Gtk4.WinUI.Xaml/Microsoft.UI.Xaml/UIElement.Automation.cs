using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	AutomationPeer? _winUIPeer;
	bool _winUIPeerCreated;

	/// <summary>The peer already made for this element, without making one.</summary>
	internal AutomationPeer? ExistingWinUIPeer => _winUIPeer;

	/// <summary>The peer of this element, from <see cref="OnCreateAutomationPeer"/>, made once.</summary>
	internal AutomationPeer? WinUIPeer
	{
		get
		{
			if (!_winUIPeerCreated)
			{
				_winUIPeerCreated = true;
				_winUIPeer = OnCreateAutomationPeer();
			}
			return _winUIPeer;
		}
	}

	/// <summary>
	/// Makes the automation peer of this element. A control returns the peer of its kind; override it to return a
	/// peer of your own (derived from <see cref="FrameworkElementAutomationPeer"/>) for a custom control.
	/// </summary>
	protected virtual AutomationPeer? OnCreateAutomationPeer() => DefaultAutomationPeers.For(this);

	/// <summary>Called once from the constructor: the engine asks this element for its UI Automation peer.</summary>
	void InitAutomation() => Peer.AutomationPeerFactory = _ => CreateEnginePeer();

	Wpf.Automation.Peers.AutomationPeer? CreateEnginePeer()
	{
		var peer = WinUIPeer;
		if (peer == null)
			return null;
		// A built-in peer is a view of the engine's own peer; a user's peer is wrapped so its overrides answer.
		return peer.IsBuiltIn ? Peer.CreateDefaultAutomationPeer() : new WinUIPeerBridge(Peer, peer);
	}
}
