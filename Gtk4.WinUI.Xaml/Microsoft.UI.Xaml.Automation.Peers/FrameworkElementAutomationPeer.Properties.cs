using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>
/// What the app set on the element with <see cref="AutomationProperties"/> and the engine's accessibility tree has
/// no attribute for: the peer answers it, and the engine's tree reads the peer.
/// </summary>
public partial class FrameworkElementAutomationPeer
{
	internal override AutomationControlType? AttachedControlType =>
		Owner is { } owner && AutomationProperties.GetAutomationControlType(owner) is var type
			&& type != AutomationControlType.Custom ? type : null;

	protected override string GetAccessKeyCore() =>
		Text(AutomationProperties.GetAccessKey(Owner), base.GetAccessKeyCore);

	protected override string GetItemTypeCore() =>
		Text(AutomationProperties.GetItemType(Owner), base.GetItemTypeCore);

	protected override string GetLocalizedControlTypeCore() =>
		Text(AutomationProperties.GetLocalizedControlType(Owner), base.GetLocalizedControlTypeCore);

	protected override string GetFullDescriptionCore() => AutomationProperties.GetFullDescription(Owner);

	protected override string GetLocalizedLandmarkTypeCore() => AutomationProperties.GetLocalizedLandmarkType(Owner);

	protected override AutomationLandmarkType GetLandmarkTypeCore() => AutomationProperties.GetLandmarkType(Owner);

	protected override bool IsDialogCore() => AutomationProperties.GetIsDialog(Owner) || base.IsDialogCore();

	protected override bool IsPeripheralCore() => AutomationProperties.GetIsPeripheral(Owner);

	protected override bool IsDataValidForFormCore() => AutomationProperties.GetIsDataValidForForm(Owner);

	// 0 is the unset value of the attached properties; the engine answers -1 for "not in a set".
	protected override int GetLevelCore() => Positive(AutomationProperties.GetLevel(Owner), base.GetLevelCore);

	protected override int GetPositionInSetCore() =>
		Positive(AutomationProperties.GetPositionInSet(Owner), base.GetPositionInSetCore);

	protected override int GetSizeOfSetCore() =>
		Positive(AutomationProperties.GetSizeOfSet(Owner), base.GetSizeOfSetCore);

	/// <summary>The culture the app set (an LCID), else the UI culture of the thread.</summary>
	protected override int GetCultureCore() =>
		AutomationProperties.GetCulture(Owner) is var culture && culture != 0
			? culture : CultureInfo.CurrentUICulture.LCID;

	protected override IReadOnlyList<AutomationPeer> GetControlledPeersCore() =>
		Peers(AutomationProperties.GetControlledPeers(Owner)) is { Count: > 0 } controlled
			? controlled : base.GetControlledPeersCore();

	protected override IList<AutomationPeerAnnotation> GetAnnotationsCore() =>
		AutomationProperties.GetAnnotations(Owner).Where(a => a != null).Select(a =>
			new AutomationPeerAnnotation(a.Type, a.Element == null ? null! : CreatePeerForElement(a.Element))).ToList();

	protected override IEnumerable<AutomationPeer> GetDescribedByCore() =>
		Peers(AutomationProperties.GetDescribedBy(Owner));

	protected override IEnumerable<AutomationPeer> GetFlowsToCore() => Peers(AutomationProperties.GetFlowsTo(Owner));

	protected override IEnumerable<AutomationPeer> GetFlowsFromCore() =>
		Peers(AutomationProperties.GetFlowsFrom(Owner));

	static string Text(string attached, global::System.Func<string> fallback) =>
		string.IsNullOrEmpty(attached) ? fallback() : attached;

	static int Positive(int attached, global::System.Func<int> fallback) => attached > 0 ? attached : fallback();

	// Only elements have peers; another DependencyObject in a relation list has none to report.
	static List<AutomationPeer> Peers<T>(IEnumerable<T> items) where T : DependencyObject =>
		items.OfType<UIElement>().Select(CreatePeerForElement).Where(p => p != null).ToList();
}
