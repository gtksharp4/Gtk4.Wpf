namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// The element-level identifiers the engine has no property of its own for. They are registered with their UI
/// Automation ids so a peer can raise a property-changed event for them, and their values come from the peer's
/// <c>Get*Core</c> members (which read the <see cref="AutomationProperties"/> of the element).
/// </summary>
public sealed partial class AutomationElementIdentifiers
{
	public static AutomationProperty AnnotationsProperty { get; } =
		UiaProperty.Of(30156, "AutomationElement", "Annotations");

	public static AutomationProperty ControlledPeersProperty { get; } =
		UiaProperty.Of(30104, "AutomationElement", "ControlledPeers");

	public static AutomationProperty CultureProperty { get; } = UiaProperty.Of(30015, "AutomationElement", "Culture");

	public static AutomationProperty DescribedByProperty { get; } =
		UiaProperty.Of(30105, "AutomationElement", "DescribedBy");

	public static AutomationProperty FlowsFromProperty { get; } =
		UiaProperty.Of(30148, "AutomationElement", "FlowsFrom");

	public static AutomationProperty FlowsToProperty { get; } = UiaProperty.Of(30106, "AutomationElement", "FlowsTo");

	public static AutomationProperty FullDescriptionProperty { get; } =
		UiaProperty.Of(30159, "AutomationElement", "FullDescription");

	public static AutomationProperty HeadingLevelProperty { get; } =
		UiaProperty.Of(30173, "AutomationElement", "HeadingLevel");

	public static AutomationProperty IsDataValidForFormProperty { get; } =
		UiaProperty.Of(30103, "AutomationElement", "IsDataValidForForm");

	public static AutomationProperty IsDialogProperty { get; } =
		UiaProperty.Of(30174, "AutomationElement", "IsDialog");

	public static AutomationProperty IsPeripheralProperty { get; } =
		UiaProperty.Of(30150, "AutomationElement", "IsPeripheral");

	public static AutomationProperty LandmarkTypeProperty { get; } =
		UiaProperty.Of(30157, "AutomationElement", "LandmarkType");

	public static AutomationProperty LevelProperty { get; } = UiaProperty.Of(30154, "AutomationElement", "Level");

	public static AutomationProperty LiveSettingProperty { get; } =
		UiaProperty.Of(30135, "AutomationElement", "LiveSetting");

	public static AutomationProperty LocalizedLandmarkTypeProperty { get; } =
		UiaProperty.Of(30158, "AutomationElement", "LocalizedLandmarkType");

	public static AutomationProperty PositionInSetProperty { get; } =
		UiaProperty.Of(30152, "AutomationElement", "PositionInSet");

	public static AutomationProperty SizeOfSetProperty { get; } =
		UiaProperty.Of(30153, "AutomationElement", "SizeOfSet");
}
