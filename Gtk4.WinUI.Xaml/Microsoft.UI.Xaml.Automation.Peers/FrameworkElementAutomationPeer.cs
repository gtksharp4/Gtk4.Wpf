using System;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using WpfPeers = System.Windows.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>The automation peer of a <see cref="FrameworkElement"/>; the base of every control's peer.</summary>
public partial class FrameworkElementAutomationPeer : AutomationPeer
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

	// The engine's own peer of the element answers what WinUI leaves alone (patterns, geometry, focus, children).
	// It is a separate instance from the one in the UI Automation tree, which is the bridge of this peer.
	WpfPeers.AutomationPeer ResolveEngine()
	{
		var element = Owner.Peer;
		var engine = element.CreateDefaultAutomationPeer() ?? new WpfPeers.FrameworkElementAutomationPeer(element);
		if (Bridge != null)
			engine.EventsSource = Bridge;
		return engine;
	}

	protected override string GetAutomationIdCore()
	{
		var id = AutomationProperties.GetAutomationId(Owner);
		return !string.IsNullOrEmpty(id) ? id : (Owner as FrameworkElement)?.Name ?? string.Empty;
	}

	protected override string GetNameCore()
	{
		var name = AutomationProperties.GetName(Owner);
		if (!string.IsNullOrEmpty(name))
			return name;
		if (GetLabeledBy() is { } label && label.GetName() is { Length: > 0 } labelName)
			return labelName;
		return ContentName();
	}

	protected override string GetClassNameCore() => Owner.GetType().Name;

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

	protected override string GetHelpTextCore() => AutomationProperties.GetHelpText(Owner);

	protected override AutomationPeer GetLabeledByCore() =>
		AutomationProperties.GetLabeledBy(Owner) is { } label ? CreatePeerForElement(label) : null!;

	/// <summary>The name the element's own content or header gives it: a button's text, a text box's header.</summary>
	internal virtual string ContentName() => Owner switch
	{
		TextBlock t => t.Text ?? string.Empty,
		TextBox t => PeerText.Of(t.Header),
		Slider s => PeerText.Of(s.Header),
		ToggleSwitch s => PeerText.Of(s.Header),
		ComboBox c => PeerText.Of(c.Header),
#if !GTK4_UWP
		Expander e => PeerText.Of(e.Header),
#endif
		ButtonBase b => PeerText.Of(b.Content),
		SelectorItem i => PeerText.Of(i.Content),
		NavigationViewItemBase n => PeerText.Of(n.Content),
		_ => string.Empty,
	};
}
