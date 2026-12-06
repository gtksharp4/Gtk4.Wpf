using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.UI.Xaml.Automation.Provider;
using WpfPeers = System.Windows.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>
/// The members of the peer that carry the relations (annotations, controlled peers, described-by, flows),
/// landmark, description and culture attributes, UI Automation navigation and the structure event.
/// </summary>
public partial class AutomationPeer
{
	// The first part of a runtime id UI Automation appends to the runtime id of the host (UiaAppendRuntimeId).
	const uint AppendRuntimeId = 0x2A;

	static int _nextRuntimeId;

	AutomationPeer? _explicitParent;

	/// <summary>A runtime id no other id generated in the process equals, for a peer to return as its own.</summary>
	public static RawElementProviderRuntimeId GenerateRawElementProviderRuntimeId() =>
		new RawElementProviderRuntimeId(AppendRuntimeId, (uint)Interlocked.Increment(ref _nextRuntimeId));

	/// <summary>The control type an app set with <c>AutomationProperties.AutomationControlType</c>, if any.</summary>
	internal virtual AutomationControlType? AttachedControlType => null;

	/// <summary>The peer set with <see cref="SetParent"/>, if any.</summary>
	internal AutomationPeer? ExplicitParent => _explicitParent;

	/// <summary>
	/// Moves in the UI Automation tree: the provider of the parent, first or last child, or next or previous
	/// sibling; <c>null</c> when there is none. A peer that provides <see cref="ICustomNavigationProvider"/> answers
	/// itself.
	/// </summary>
	public object Navigate(AutomationNavigationDirection direction) =>
		GetPattern(PatternInterface.CustomNavigation) is ICustomNavigationProvider custom
			? custom.NavigateCustom(direction)
			: NavigateCore(direction);

	/// <summary>The provider of the peer at a point (the point of <see cref="GetPeerFromPoint"/>), or null.</summary>
	public object GetElementFromPoint(global::Windows.Foundation.Point pointInWindowCoordinates) =>
		GetElementFromPointCore(pointInWindowCoordinates);

	/// <summary>The provider of the peer in this subtree that has the keyboard focus, or null.</summary>
	public object GetFocusedElement() => GetFocusedElementCore();

	public IReadOnlyList<AutomationPeer> GetControlledPeers() => GetControlledPeersCore();

	public IList<AutomationPeerAnnotation> GetAnnotations() => GetAnnotationsCore();

	/// <summary>
	/// Sets the parent the peer reports, for a peer (an item peer) whose parent the engine cannot find by itself.
	/// </summary>
	public void SetParent(AutomationPeer peer)
	{
		_explicitParent = peer;
		EngineOrBridge?.SetParent(peer?.EngineOrBridge);
	}

	/// <summary>
	/// Raises a structure change of the children of this peer. A child that was added raises it about itself, as the
	/// engine does; every other kind is raised from this peer about <paramref name="child"/> (or about itself when
	/// <paramref name="child"/> is null).
	/// </summary>
	public void RaiseStructureChangedEvent(AutomationStructureChangeType structureChangeType, AutomationPeer child)
	{
		var type = (global::System.Windows.Automation.StructureChangeType)(int)structureChangeType;
		var source = EngineOrBridge;
		if (source == null)
			return;
		var subject = child?.EngineOrBridge ?? source;
		if (structureChangeType == AutomationStructureChangeType.ChildAdded && child?.EngineOrBridge is { } added)
			added.RaiseStructureChanged(type, added);
		else
			source.RaiseStructureChanged(type, subject);
	}

	public AutomationLandmarkType GetLandmarkType() => GetLandmarkTypeCore();

	public string GetLocalizedLandmarkType() => GetLocalizedLandmarkTypeCore();

	public bool IsPeripheral() => IsPeripheralCore();

	public bool IsDataValidForForm() => IsDataValidForFormCore();

	public string GetFullDescription() => GetFullDescriptionCore();

	public int GetCulture() => GetCultureCore();

	protected virtual object NavigateCore(AutomationNavigationDirection direction)
	{
		var target = direction switch
		{
			AutomationNavigationDirection.Parent => GetParent(),
			AutomationNavigationDirection.FirstChild => GetChildren()?.FirstOrDefault(),
			AutomationNavigationDirection.LastChild => GetChildren()?.LastOrDefault(),
			AutomationNavigationDirection.NextSibling => Sibling(1),
			AutomationNavigationDirection.PreviousSibling => Sibling(-1),
			_ => null,
		};
		return target == null ? null! : ProviderFromPeer(target);
	}

	protected virtual object GetElementFromPointCore(global::Windows.Foundation.Point pointInWindowCoordinates) =>
		GetPeerFromPoint(pointInWindowCoordinates) is { } peer ? ProviderFromPeer(peer) : null!;

	protected virtual object GetFocusedElementCore() =>
		FindFocused(this) is { } peer ? ProviderFromPeer(peer) : null!;

	protected virtual IReadOnlyList<AutomationPeer> GetControlledPeersCore() =>
		Engine?.GetControlledPeers()?.Select(FromEngine).OfType<AutomationPeer>().ToList()
			?? new List<AutomationPeer>();

	protected virtual IList<AutomationPeerAnnotation> GetAnnotationsCore() => new List<AutomationPeerAnnotation>();

	protected virtual AutomationLandmarkType GetLandmarkTypeCore() => AutomationLandmarkType.None;

	protected virtual string GetLocalizedLandmarkTypeCore() => string.Empty;

	protected virtual bool IsPeripheralCore() => false;

	protected virtual bool IsDataValidForFormCore() => false;

	protected virtual string GetFullDescriptionCore() => string.Empty;

	protected virtual IEnumerable<AutomationPeer> GetDescribedByCore() => Enumerable.Empty<AutomationPeer>();

	protected virtual IEnumerable<AutomationPeer> GetFlowsToCore() => Enumerable.Empty<AutomationPeer>();

	protected virtual IEnumerable<AutomationPeer> GetFlowsFromCore() => Enumerable.Empty<AutomationPeer>();

	protected virtual int GetCultureCore() => 0;

	AutomationPeer? Sibling(int step)
	{
		var siblings = GetParent()?.GetChildren()?.ToList();
		if (siblings == null)
			return null;
		int index = siblings.IndexOf(this);
		// A sibling list built from engine peers holds other wrappers of this peer: compare by engine peer too.
		if (index < 0 && EngineOrBridge is { } mine)
			index = siblings.FindIndex(p => ReferenceEquals(p.EngineOrBridge, mine));
		int target = index + step;
		return index < 0 || target < 0 || target >= siblings.Count ? null : siblings[target];
	}

	static AutomationPeer? FindFocused(AutomationPeer peer)
	{
		if (peer.HasKeyboardFocus())
			return peer;
		var children = peer.GetChildren();
		if (children != null)
			foreach (var child in children)
				if (FindFocused(child) is { } found)
					return found;
		return null;
	}
}
