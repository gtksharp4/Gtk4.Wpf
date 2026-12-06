using System.Collections.Generic;
using Microsoft.UI.Xaml.Automation.Peers;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// The relations and landmark attributes. The engine's accessibility tree has no attribute for them, so they are
/// stored on the element and read by its peer (<c>GetAnnotationsCore</c>, <c>GetControlledPeersCore</c>,
/// <c>GetDescribedByCore</c>, <c>GetFlowsToCore</c>, <c>GetFlowsFromCore</c>, <c>GetLandmarkTypeCore</c>,
/// <c>GetLocalizedLandmarkTypeCore</c>), which UI Automation clients and the app's own peers see.
/// </summary>
public sealed partial class AutomationProperties
{
	public static DependencyProperty AnnotationsProperty { get; } = RegisterAttached("Annotations",
		typeof(IList<AutomationAnnotation>), null!, null);

	public static DependencyProperty ControlledPeersProperty { get; } = RegisterAttached("ControlledPeers",
		typeof(IList<UIElement>), null!, null);

	public static DependencyProperty DescribedByProperty { get; } = RegisterAttached("DescribedBy",
		typeof(IList<DependencyObject>), null!, null);

	public static DependencyProperty FlowsFromProperty { get; } = RegisterAttached("FlowsFrom",
		typeof(IList<DependencyObject>), null!, null);

	public static DependencyProperty FlowsToProperty { get; } = RegisterAttached("FlowsTo",
		typeof(IList<DependencyObject>), null!, null);

	public static DependencyProperty LandmarkTypeProperty { get; } = RegisterAttached("LandmarkType",
		typeof(AutomationLandmarkType), AutomationLandmarkType.None,
		Notify(() => AutomationElementIdentifiers.LandmarkTypeProperty));

	public static DependencyProperty LocalizedLandmarkTypeProperty { get; } = String("LocalizedLandmarkType",
		() => AutomationElementIdentifiers.LocalizedLandmarkTypeProperty);

	/// <summary>
	/// The control type a peer reports for the element when it is set; the peer's own type applies while it is unset.
	/// </summary>
	public static DependencyProperty AutomationControlTypeProperty { get; } = RegisterAttached(
		"AutomationControlType", typeof(AutomationControlType), AutomationControlType.Custom, null);

	public static IList<AutomationAnnotation> GetAnnotations(DependencyObject element) =>
		GetOrCreate<AutomationAnnotation>(element, AnnotationsProperty);

	public static IList<UIElement> GetControlledPeers(DependencyObject element) =>
		GetOrCreate<UIElement>(element, ControlledPeersProperty);

	public static IList<DependencyObject> GetDescribedBy(DependencyObject element) =>
		GetOrCreate<DependencyObject>(element, DescribedByProperty);

	public static IList<DependencyObject> GetFlowsFrom(DependencyObject element) =>
		GetOrCreate<DependencyObject>(element, FlowsFromProperty);

	public static IList<DependencyObject> GetFlowsTo(DependencyObject element) =>
		GetOrCreate<DependencyObject>(element, FlowsToProperty);

	public static AutomationLandmarkType GetLandmarkType(DependencyObject element) =>
		(AutomationLandmarkType)Require(element).GetValue(LandmarkTypeProperty);

	public static void SetLandmarkType(DependencyObject element, AutomationLandmarkType value) =>
		Require(element).SetValue(LandmarkTypeProperty, value);

	public static string GetLocalizedLandmarkType(DependencyObject element) =>
		(string)Require(element).GetValue(LocalizedLandmarkTypeProperty);

	public static void SetLocalizedLandmarkType(DependencyObject element, string value) =>
		Require(element).SetValue(LocalizedLandmarkTypeProperty, value ?? string.Empty);

	public static AutomationControlType GetAutomationControlType(UIElement element) =>
		(AutomationControlType)Require(element).GetValue(AutomationControlTypeProperty);

	public static void SetAutomationControlType(UIElement element, AutomationControlType value) =>
		Require(element).SetValue(AutomationControlTypeProperty, value);

	// The collections are created on first use and owned by the element, as in WinUI where XAML fills them.
	static IList<T> GetOrCreate<T>(DependencyObject element, DependencyProperty property)
	{
		Require(element);
		if (element.GetValue(property) is IList<T> existing)
			return existing;
		var created = new List<T>();
		element.SetValue(property, created);
		return created;
	}
}
