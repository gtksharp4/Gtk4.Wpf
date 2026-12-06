using WpfAutomation = System.Windows.Automation;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>Identifies a UI Automation property in a property-changed event.</summary>
public sealed class AutomationProperty
{
	internal AutomationProperty(WpfAutomation.AutomationProperty engine)
	{
		Engine = engine;
	}

	internal WpfAutomation.AutomationProperty Engine { get; }
}

/// <summary>The UI Automation property identifiers of an element (the ones the engine tracks).</summary>
public sealed partial class AutomationElementIdentifiers
{
	AutomationElementIdentifiers()
	{
	}

	public static AutomationProperty AcceleratorKeyProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.AcceleratorKeyProperty);

	public static AutomationProperty AccessKeyProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.AccessKeyProperty);

	public static AutomationProperty AutomationIdProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.AutomationIdProperty);

	public static AutomationProperty BoundingRectangleProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.BoundingRectangleProperty);

	public static AutomationProperty ClassNameProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.ClassNameProperty);

	public static AutomationProperty ClickablePointProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.ClickablePointProperty);

	public static AutomationProperty ControlTypeProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.ControlTypeProperty);

	public static AutomationProperty HasKeyboardFocusProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.HasKeyboardFocusProperty);

	public static AutomationProperty HelpTextProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.HelpTextProperty);

	public static AutomationProperty IsContentElementProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.IsContentElementProperty);

	public static AutomationProperty IsControlElementProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.IsControlElementProperty);

	public static AutomationProperty IsEnabledProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.IsEnabledProperty);

	public static AutomationProperty IsKeyboardFocusableProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.IsKeyboardFocusableProperty);

	public static AutomationProperty IsOffscreenProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.IsOffscreenProperty);

	public static AutomationProperty IsPasswordProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.IsPasswordProperty);

	public static AutomationProperty IsRequiredForFormProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.IsRequiredForFormProperty);

	public static AutomationProperty ItemStatusProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.ItemStatusProperty);

	public static AutomationProperty ItemTypeProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.ItemTypeProperty);

	public static AutomationProperty LabeledByProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.LabeledByProperty);

	public static AutomationProperty LocalizedControlTypeProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.LocalizedControlTypeProperty);

	public static AutomationProperty NameProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.NameProperty);

	public static AutomationProperty OrientationProperty { get; } =
		new AutomationProperty(WpfAutomation.AutomationElementIdentifiers.OrientationProperty);
}
