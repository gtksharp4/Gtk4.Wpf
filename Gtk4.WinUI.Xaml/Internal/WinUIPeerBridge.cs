using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Automation.Peers;
using Wpf = System.Windows;
using WpfAutomation = System.Windows.Automation;
using WpfPeers = System.Windows.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// Puts a WinUI peer a user type returned from <c>OnCreateAutomationPeer</c> into the engine's UI Automation tree:
/// every question the engine asks is answered by the WinUI peer, so its overridden <c>*Core</c> members and
/// patterns are what an in-process UI Automation client reads.
/// </summary>
sealed class WinUIPeerBridge : WpfPeers.FrameworkElementAutomationPeer
{
	internal WinUIPeerBridge(Wpf.FrameworkElement owner, AutomationPeer peer) : base(owner)
	{
		Peer = peer;
		peer.Bridge = this;
		// Events the engine default peer raises (toggle, expand) come from this node of the tree.
		if (peer.Engine is { } engine)
			engine.EventsSource = this;
	}

	// The engine's own peer of the element: it knows the role, the accessible target and the state to push.
	WpfPeers.UIElementAutomationPeer? Default => Peer.Engine as WpfPeers.UIElementAutomationPeer;

	internal override Gtk.AccessibleRole? AccessibleRole => Default is { } d ? d.AccessibleRole : base.AccessibleRole;

	internal override bool AffectsAccessible(Wpf.DependencyProperty property) =>
		base.AffectsAccessible(property) || (Default?.AffectsAccessible(property) ?? false);

	internal override Gtk.Widget Target(Gtk.Widget widget) => Default is { } d ? d.Target(widget) : widget;

	internal override void PushState(Gtk.Widget widget) => Default?.PushState(widget);

	internal override void OwnerPropertyChanged(Wpf.DependencyPropertyChangedEventArgs e) =>
		Default?.OwnerPropertyChanged(e);

	// A custom peer's IsControlElementCore / IsContentElementCore override wins, as in WinUI.
	internal override bool ResolveIsControlElement() => Peer.IsControlElement();

	internal override bool ResolveIsContentElement() => Peer.IsContentElement();

	internal AutomationPeer Peer { get; }

	public override object? GetPattern(WpfPeers.PatternInterface patternInterface)
	{
		if (PatternBridge.Map(patternInterface) is not { } mapped)
			return null;
		var winui = Peer.GetPattern(mapped);
		// Patterns the bridge has no adapter for (text, grid, window) stay as the engine peer answers them.
		return PatternBridge.ToEngine(patternInterface, winui)
			?? (winui == null && !PatternBridge.IsBridged(patternInterface) ? Peer.Engine?.GetPattern(patternInterface) : null);
	}

	protected override string GetNameCore() => Peer.GetName();

	protected override string GetAutomationIdCore() => Peer.GetAutomationId();

	protected override string GetClassNameCore() => Peer.GetClassName();

	protected override string GetHelpTextCore() => Peer.GetHelpText();

	protected override string GetAcceleratorKeyCore() => Peer.GetAcceleratorKey();

	protected override string GetAccessKeyCore() => Peer.GetAccessKey();

	protected override string GetItemStatusCore() => Peer.GetItemStatus();

	protected override string GetItemTypeCore() => Peer.GetItemType();

	protected override string GetLocalizedControlTypeCore() => Peer.GetLocalizedControlType();

	protected override WpfPeers.AutomationControlType GetAutomationControlTypeCore()
	{
		var type = Peer.GetAutomationControlType();
		return type > AutomationControlType.Separator ? WpfPeers.AutomationControlType.Custom
			: (WpfPeers.AutomationControlType)(int)type;
	}

	protected override WpfPeers.AutomationOrientation GetOrientationCore() =>
		(WpfPeers.AutomationOrientation)(int)Peer.GetOrientation();

	protected override WpfAutomation.AutomationLiveSetting GetLiveSettingCore() =>
		(WpfAutomation.AutomationLiveSetting)(int)Peer.GetLiveSetting();

	protected override bool HasKeyboardFocusCore() => Peer.HasKeyboardFocus();

	protected override bool IsContentElementCore() => Peer.IsContentElement();

	protected override bool IsControlElementCore() => Peer.IsControlElement();

	protected override bool IsEnabledCore() => Peer.IsEnabled();

	protected override bool IsKeyboardFocusableCore() => Peer.IsKeyboardFocusable();

	protected override bool IsOffscreenCore() => Peer.IsOffscreen();

	protected override bool IsPasswordCore() => Peer.IsPassword();

	protected override bool IsRequiredForFormCore() => Peer.IsRequiredForForm();

	protected override bool IsDialogCore() => Peer.IsDialog();

	protected override int GetPositionInSetCore() => Peer.GetPositionInSet();

	protected override int GetSizeOfSetCore() => Peer.GetSizeOfSet();

	protected override int GetLevelCore() => Peer.GetLevel();

	protected override void SetFocusCore() => Peer.SetFocus();

	protected override WpfPeers.AutomationPeer? GetLabeledByCore() => Peer.GetLabeledBy()?.EngineOrBridge;

	protected override List<WpfPeers.AutomationPeer>? GetControlledPeersCore()
	{
		var controlled = Peer.GetControlledPeers().Select(c => c is FrameworkElementAutomationPeer fe
				? fe.Owner.Peer.GetAutomationPeer() : c?.EngineOrBridge)
			.OfType<WpfPeers.AutomationPeer>().ToList();
		return controlled.Count > 0 ? controlled : null;
	}

	protected override Wpf.Rect GetBoundingRectangleCore()
	{
		var r = Peer.GetBoundingRectangle();
		return r.Width <= 0 && r.Height <= 0 ? Wpf.Rect.Empty : new Wpf.Rect(r.X, r.Y, r.Width, r.Height);
	}

	protected override Wpf.Point GetClickablePointCore()
	{
		var p = Peer.GetClickablePoint();
		return new Wpf.Point(p.X, p.Y);
	}

	protected override List<WpfPeers.AutomationPeer>? GetChildrenCore()
	{
		var children = Peer.GetChildren()?.Select(c => c?.EngineOrBridge).OfType<WpfPeers.AutomationPeer>().ToList();
		return children == null || children.Count == 0 ? null : children;
	}
}
