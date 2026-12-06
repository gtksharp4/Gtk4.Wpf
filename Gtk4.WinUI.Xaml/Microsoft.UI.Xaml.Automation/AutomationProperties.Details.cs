using System;
using Microsoft.UI.Xaml.Automation.Peers;
using WpfAutomation = System.Windows.Automation;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// The descriptive attached properties. Accelerator key, item status and required-for-form reach the engine's
/// UI Automation property of the same name; the others (full description, access key, item type, set position,
/// level, culture, localized control type, dialog and peripheral flags) are stored and readable, because the
/// engine's accessibility tree has no attribute for them.
/// </summary>
public sealed partial class AutomationProperties
{
	public static DependencyProperty FullDescriptionProperty { get; } =
		String("FullDescription", () => AutomationElementIdentifiers.FullDescriptionProperty);

	public static DependencyProperty AccessKeyProperty { get; } =
		String("AccessKey", () => AutomationElementIdentifiers.AccessKeyProperty);

	public static DependencyProperty ItemTypeProperty { get; } =
		String("ItemType", () => AutomationElementIdentifiers.ItemTypeProperty);

	public static DependencyProperty LocalizedControlTypeProperty { get; } =
		String("LocalizedControlType", () => AutomationElementIdentifiers.LocalizedControlTypeProperty);

	public static DependencyProperty AcceleratorKeyProperty { get; } = RegisterAttached("AcceleratorKey",
		typeof(string), string.Empty, (d, e) => Apply(d, peer =>
			WpfAutomation.AutomationProperties.SetAcceleratorKey(peer, (string)e.NewValue)));

	public static DependencyProperty ItemStatusProperty { get; } = RegisterAttached("ItemStatus",
		typeof(string), string.Empty, (d, e) => Apply(d, peer =>
			WpfAutomation.AutomationProperties.SetItemStatus(peer, (string)e.NewValue)));

	public static DependencyProperty IsRequiredForFormProperty { get; } = RegisterAttached("IsRequiredForForm",
		typeof(bool), false, (d, e) => Apply(d, peer =>
			WpfAutomation.AutomationProperties.SetIsRequiredForForm(peer, (bool)e.NewValue)));

	public static DependencyProperty IsDialogProperty { get; } = RegisterAttached("IsDialog",
		typeof(bool), false,
		Notify(() => AutomationElementIdentifiers.IsDialogProperty));

	public static DependencyProperty IsPeripheralProperty { get; } = RegisterAttached("IsPeripheral",
		typeof(bool), false,
		Notify(() => AutomationElementIdentifiers.IsPeripheralProperty));

	public static DependencyProperty IsDataValidForFormProperty { get; } = RegisterAttached("IsDataValidForForm",
		typeof(bool), false,
		Notify(() => AutomationElementIdentifiers.IsDataValidForFormProperty));

	public static DependencyProperty LevelProperty { get; } = RegisterAttached("Level", typeof(int), 0,
		Notify(() => AutomationElementIdentifiers.LevelProperty));

	public static DependencyProperty PositionInSetProperty { get; } = RegisterAttached("PositionInSet",
		typeof(int), 0,
		Notify(() => AutomationElementIdentifiers.PositionInSetProperty));

	public static DependencyProperty SizeOfSetProperty { get; } = RegisterAttached("SizeOfSet", typeof(int), 0,
		Notify(() => AutomationElementIdentifiers.SizeOfSetProperty));

	public static DependencyProperty CultureProperty { get; } = RegisterAttached("Culture", typeof(int), 0,
		Notify(() => AutomationElementIdentifiers.CultureProperty));

	public static string GetFullDescription(DependencyObject element) =>
		(string)Require(element).GetValue(FullDescriptionProperty);

	public static void SetFullDescription(DependencyObject element, string value) =>
		Require(element).SetValue(FullDescriptionProperty, value ?? string.Empty);

	public static string GetAccessKey(DependencyObject element) =>
		(string)Require(element).GetValue(AccessKeyProperty);

	public static void SetAccessKey(DependencyObject element, string value) =>
		Require(element).SetValue(AccessKeyProperty, value ?? string.Empty);

	public static string GetItemType(DependencyObject element) =>
		(string)Require(element).GetValue(ItemTypeProperty);

	public static void SetItemType(DependencyObject element, string value) =>
		Require(element).SetValue(ItemTypeProperty, value ?? string.Empty);

	public static string GetLocalizedControlType(DependencyObject element) =>
		(string)Require(element).GetValue(LocalizedControlTypeProperty);

	public static void SetLocalizedControlType(DependencyObject element, string value) =>
		Require(element).SetValue(LocalizedControlTypeProperty, value ?? string.Empty);

	public static string GetAcceleratorKey(DependencyObject element) =>
		(string)Require(element).GetValue(AcceleratorKeyProperty);

	public static void SetAcceleratorKey(DependencyObject element, string value) =>
		Require(element).SetValue(AcceleratorKeyProperty, value ?? string.Empty);

	public static string GetItemStatus(DependencyObject element) =>
		(string)Require(element).GetValue(ItemStatusProperty);

	public static void SetItemStatus(DependencyObject element, string value) =>
		Require(element).SetValue(ItemStatusProperty, value ?? string.Empty);

	public static bool GetIsRequiredForForm(DependencyObject element) =>
		(bool)Require(element).GetValue(IsRequiredForFormProperty);

	public static void SetIsRequiredForForm(DependencyObject element, bool value) =>
		Require(element).SetValue(IsRequiredForFormProperty, value);

	public static bool GetIsDialog(DependencyObject element) => (bool)Require(element).GetValue(IsDialogProperty);

	public static void SetIsDialog(DependencyObject element, bool value) =>
		Require(element).SetValue(IsDialogProperty, value);

	public static bool GetIsPeripheral(DependencyObject element) =>
		(bool)Require(element).GetValue(IsPeripheralProperty);

	public static void SetIsPeripheral(DependencyObject element, bool value) =>
		Require(element).SetValue(IsPeripheralProperty, value);

	public static bool GetIsDataValidForForm(DependencyObject element) =>
		(bool)Require(element).GetValue(IsDataValidForFormProperty);

	public static void SetIsDataValidForForm(DependencyObject element, bool value) =>
		Require(element).SetValue(IsDataValidForFormProperty, value);

	public static int GetLevel(DependencyObject element) => (int)Require(element).GetValue(LevelProperty);

	public static void SetLevel(DependencyObject element, int value) =>
		Require(element).SetValue(LevelProperty, value);

	public static int GetPositionInSet(DependencyObject element) =>
		(int)Require(element).GetValue(PositionInSetProperty);

	public static void SetPositionInSet(DependencyObject element, int value) =>
		Require(element).SetValue(PositionInSetProperty, value);

	public static int GetSizeOfSet(DependencyObject element) => (int)Require(element).GetValue(SizeOfSetProperty);

	public static void SetSizeOfSet(DependencyObject element, int value) =>
		Require(element).SetValue(SizeOfSetProperty, value);

	public static int GetCulture(DependencyObject element) => (int)Require(element).GetValue(CultureProperty);

	public static void SetCulture(DependencyObject element, int value) =>
		Require(element).SetValue(CultureProperty, value);

	static DependencyProperty String(string name, Func<AutomationProperty>? identifier = null) =>
		RegisterAttached(name, typeof(string), string.Empty, identifier == null ? null : Notify(identifier));

	// A property the engine tree has no attribute of reaches clients that listen for it as a property-changed event.
	static PropertyChangedCallback Notify(Func<AutomationProperty> identifier) => (d, e) =>
	{
		if (d is UIElement { ExistingWinUIPeer: { } peer }
			&& AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged))
			peer.RaisePropertyChangedEvent(identifier(), e.OldValue, e.NewValue);
	};

	static DependencyProperty RegisterAttached(string name, global::System.Type type, object defaultValue,
		PropertyChangedCallback? changed) => DependencyProperty.RegisterAttached(name, type,
			typeof(AutomationProperties), new PropertyMetadata(defaultValue, changed));
}
