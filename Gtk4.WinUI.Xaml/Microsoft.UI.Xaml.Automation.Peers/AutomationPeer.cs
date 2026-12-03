using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Automation.Provider;
using WpfPeers = System.Windows.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>
/// What UI Automation clients read about an element. The built-in peers answer from the engine's peer of the same
/// element (<see cref="Engine"/>); a peer a user type returns from <c>OnCreateAutomationPeer</c> is put in the
/// engine's UI Automation tree through a bridge, so an overridden <c>*Core</c> member is what clients see.
/// </summary>
public class AutomationPeer : DependencyObject
{
	AutomationPeer? _eventsSource;

	protected AutomationPeer()
	{
	}

	/// <summary>The engine peer the default answers come from; <c>null</c> for a peer with no element.</summary>
	internal virtual WpfPeers.AutomationPeer? Engine => null;

	/// <summary>The engine bridge of a custom peer, set when the engine adopted it.</summary>
	internal WpfPeers.AutomationPeer? Bridge { get; set; }

	/// <summary>The peer that stands for this one in the engine's UI Automation tree.</summary>
	internal WpfPeers.AutomationPeer? EngineOrBridge => Bridge ?? Engine;

	internal bool IsBuiltIn => GetType().Assembly == typeof(AutomationPeer).Assembly;

	public AutomationPeer? EventsSource
	{
		get => _eventsSource;
		set
		{
			_eventsSource = value;
			if (EngineOrBridge is { } engine)
				engine.EventsSource = value?.EngineOrBridge;
		}
	}

	public static bool ListenerExists(AutomationEvents eventId) =>
		MapEvent(eventId) is { } mapped && WpfPeers.AutomationPeer.ListenerExists(mapped);

	public object? GetPattern(PatternInterface patternInterface) => GetPatternCore(patternInterface);

	public void RaiseAutomationEvent(AutomationEvents eventId)
	{
		if (MapEvent(eventId) is { } mapped)
			EngineOrBridge?.RaiseAutomationEvent(mapped);
	}

	public void RaisePropertyChangedEvent(AutomationProperty automationProperty, object oldValue, object newValue)
	{
		if (automationProperty == null) throw new ArgumentNullException(nameof(automationProperty));
		EngineOrBridge?.RaisePropertyChangedEvent(automationProperty.Engine, oldValue, newValue);
	}

	public string GetAcceleratorKey() => GetAcceleratorKeyCore();

	public string GetAccessKey() => GetAccessKeyCore();

	public AutomationControlType GetAutomationControlType() => GetAutomationControlTypeCore();

	public string GetAutomationId() => GetAutomationIdCore();

	public global::Windows.Foundation.Rect GetBoundingRectangle() => GetBoundingRectangleCore();

	public IList<AutomationPeer> GetChildren() => GetChildrenCore();

	public string GetClassName() => GetClassNameCore();

	public global::Windows.Foundation.Point GetClickablePoint() => GetClickablePointCore();

	public string GetHelpText() => GetHelpTextCore();

	public string GetItemStatus() => GetItemStatusCore();

	public string GetItemType() => GetItemTypeCore();

	public AutomationPeer GetLabeledBy() => GetLabeledByCore();

	public string GetLocalizedControlType() => GetLocalizedControlTypeCore();

	public string GetName() => GetNameCore();

	public AutomationOrientation GetOrientation() => GetOrientationCore();

	public bool HasKeyboardFocus() => HasKeyboardFocusCore();

	public bool IsContentElement() => IsContentElementCore();

	public bool IsControlElement() => IsControlElementCore();

	public bool IsEnabled() => IsEnabledCore();

	public bool IsKeyboardFocusable() => IsKeyboardFocusableCore();

	public bool IsOffscreen() => IsOffscreenCore();

	public bool IsPassword() => IsPasswordCore();

	public bool IsRequiredForForm() => IsRequiredForFormCore();

	public void SetFocus() => SetFocusCore();

	public AutomationPeer GetParent() => FromEngine(Engine?.GetParent())!;

	public void InvalidatePeer() => Engine?.InvalidatePeer();

	public AutomationPeer GetPeerFromPoint(global::Windows.Foundation.Point point) => GetPeerFromPointCore(point);

	public AutomationLiveSetting GetLiveSetting() => GetLiveSettingCore();

	public int GetPositionInSet() => GetPositionInSetCore();

	public int GetSizeOfSet() => GetSizeOfSetCore();

	public int GetLevel() => GetLevelCore();

	public AutomationHeadingLevel GetHeadingLevel() => GetHeadingLevelCore();

	public bool IsDialog() => IsDialogCore();

	protected IRawElementProviderSimple ProviderFromPeer(AutomationPeer peer) =>
		new IRawElementProviderSimple(peer ?? throw new ArgumentNullException(nameof(peer)));

	protected AutomationPeer PeerFromProvider(IRawElementProviderSimple provider) =>
		(provider ?? throw new ArgumentNullException(nameof(provider))).Peer;

	protected virtual object? GetPatternCore(PatternInterface patternInterface) =>
		PatternBridge.Map(patternInterface) is { } mapped
			? PatternBridge.ToWinUI(patternInterface, Engine?.GetPattern(mapped))
			: null;

	protected virtual string GetAcceleratorKeyCore() => Engine?.GetAcceleratorKey() ?? string.Empty;

	protected virtual string GetAccessKeyCore() => Engine?.GetAccessKey() ?? string.Empty;

	protected virtual AutomationControlType GetAutomationControlTypeCore() =>
		Engine == null ? AutomationControlType.Custom : (AutomationControlType)(int)Engine.GetAutomationControlType();

	protected virtual string GetAutomationIdCore() => Engine?.GetAutomationId() ?? string.Empty;

	protected virtual global::Windows.Foundation.Rect GetBoundingRectangleCore()
	{
		var r = Engine?.GetBoundingRectangle() ?? System.Windows.Rect.Empty;
		return r.IsEmpty ? default : new global::Windows.Foundation.Rect(r.X, r.Y, r.Width, r.Height);
	}

	protected virtual IList<AutomationPeer> GetChildrenCore() =>
		Engine?.GetChildren()?.Select(FromEngine).OfType<AutomationPeer>().ToList()!;

	protected virtual string GetClassNameCore() => Engine?.GetClassName() ?? string.Empty;

	protected virtual global::Windows.Foundation.Point GetClickablePointCore()
	{
		var p = Engine?.GetClickablePoint() ?? new System.Windows.Point(double.NaN, double.NaN);
		return new global::Windows.Foundation.Point(p.X, p.Y);
	}

	protected virtual string GetHelpTextCore() => Engine?.GetHelpText() ?? string.Empty;

	protected virtual string GetItemStatusCore() => Engine?.GetItemStatus() ?? string.Empty;

	protected virtual string GetItemTypeCore() => Engine?.GetItemType() ?? string.Empty;

	protected virtual AutomationPeer GetLabeledByCore() => FromEngine(Engine?.GetLabeledBy())!;

	protected virtual string GetLocalizedControlTypeCore() => Engine?.GetLocalizedControlType() ?? string.Empty;

	protected virtual string GetNameCore() => Engine?.GetName() ?? string.Empty;

	protected virtual AutomationOrientation GetOrientationCore() =>
		Engine == null ? AutomationOrientation.None : (AutomationOrientation)(int)Engine.GetOrientation();

	protected virtual bool HasKeyboardFocusCore() => Engine?.HasKeyboardFocus() ?? false;

	protected virtual bool IsContentElementCore() => Engine?.IsContentElement() ?? true;

	protected virtual bool IsControlElementCore() => Engine?.IsControlElement() ?? true;

	protected virtual bool IsEnabledCore() => Engine?.IsEnabled() ?? true;

	protected virtual bool IsKeyboardFocusableCore() => Engine?.IsKeyboardFocusable() ?? false;

	protected virtual bool IsOffscreenCore() => Engine?.IsOffscreen() ?? false;

	protected virtual bool IsPasswordCore() => Engine?.IsPassword() ?? false;

	protected virtual bool IsRequiredForFormCore() => Engine?.IsRequiredForForm() ?? false;

	protected virtual void SetFocusCore() => Engine?.SetFocus();

	protected virtual AutomationPeer GetPeerFromPointCore(global::Windows.Foundation.Point point) =>
		FromEngine(Engine?.GetPeerFromPoint(new System.Windows.Point(point.X, point.Y)))!;

	protected virtual AutomationLiveSetting GetLiveSettingCore() =>
		Engine == null ? AutomationLiveSetting.Off : (AutomationLiveSetting)(int)Engine.GetLiveSetting();

	protected virtual int GetPositionInSetCore() => Engine?.GetPositionInSet() ?? -1;

	protected virtual int GetSizeOfSetCore() => Engine?.GetSizeOfSet() ?? -1;

	protected virtual int GetLevelCore() => Engine?.GetLevel() ?? -1;

	protected virtual AutomationHeadingLevel GetHeadingLevelCore() =>
		Engine == null ? AutomationHeadingLevel.None : (AutomationHeadingLevel)(int)Engine.GetHeadingLevel();

	protected virtual bool IsDialogCore() => Engine?.IsDialog() ?? false;

	/// <summary>The pattern of the engine peer as the WinUI provider <typeparamref name="T"/>, or a throw.</summary>
	internal T Provider<T>(PatternInterface pattern) where T : class =>
		PatternBridge.ToWinUI(pattern, PatternBridge.Map(pattern) is { } mapped ? Engine?.GetPattern(mapped) : null) as T
		?? throw new NotSupportedException($"The element does not support the {pattern} pattern.");

	/// <summary><c>this</c> when the engine peer supports <paramref name="pattern"/>, for peers that are providers.</summary>
	internal object? SelfIfSupported(PatternInterface pattern) =>
		PatternBridge.Map(pattern) is { } mapped && Engine?.GetPattern(mapped) != null ? this : null;

	static readonly ConditionalWeakTable<WpfPeers.AutomationPeer, EnginePeerWrapper> _wrappers =
		new ConditionalWeakTable<WpfPeers.AutomationPeer, EnginePeerWrapper>();

	/// <summary>The WinUI peer for an engine peer: the element's own, a custom one's, or a plain wrapper.</summary>
	internal static AutomationPeer? FromEngine(WpfPeers.AutomationPeer? engine)
	{
		if (engine == null)
			return null;
		if (engine is WinUIPeerBridge bridge)
			return bridge.Peer;
		if (engine is WpfPeers.UIElementAutomationPeer ue && UIElement.OwnerOf(ue.Owner) is { } element
			&& element.WinUIPeer is { } own && own.Engine == engine)
			return own;
		return _wrappers.GetValue(engine, e => new EnginePeerWrapper(e));
	}

	internal static WpfPeers.AutomationEvents? MapEvent(AutomationEvents eventId) =>
		Enum.TryParse<WpfPeers.AutomationEvents>(eventId.ToString(), out var mapped) ? mapped : null;
}

/// <summary>An engine peer of an element with no WinUI peer of its own (a template part, a panel).</summary>
sealed class EnginePeerWrapper : AutomationPeer
{
	readonly WpfPeers.AutomationPeer _engine;

	internal EnginePeerWrapper(WpfPeers.AutomationPeer engine)
	{
		_engine = engine;
	}

	internal override WpfPeers.AutomationPeer? Engine => _engine;
}
