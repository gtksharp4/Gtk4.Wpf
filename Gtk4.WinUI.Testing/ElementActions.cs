using System;
using System.Windows.Automation;
using WpfActions = Gtk4.Wpf.Testing.ElementActions;

namespace Gtk4.WinUI.Testing;

/// <summary>
/// Semantic actions through the UI Automation patterns that the WinUI layer's automation peers expose. They
/// skip native input handling: use <see cref="WinUIAppHost.Input"/> for tests that depend on key or mouse events.
/// </summary>
public static class ElementActions
{
	/// <summary>Invokes the element (a button press). A list item with no Invoke pattern is selected instead.</summary>
	public static void Click(this AutomationElement element) => WpfActions.Click(element);

	/// <summary>Invokes the element through the Invoke pattern; throws when it has none.</summary>
	public static void Invoke(this AutomationElement element) => WpfActions.AsInvoke(element).Invoke();

	/// <summary>Replaces the element's text through the Value pattern.</summary>
	public static void SetText(this AutomationElement element, string text) => WpfActions.Type(element, text);

	/// <summary>The element's current text: the Value pattern when it has one, else its name.</summary>
	public static string GetText(this AutomationElement element) => WpfActions.GetText(element);

	/// <summary>The current state of a check box or toggle.</summary>
	public static ToggleState AsToggleState(this AutomationElement element) =>
		WpfActions.AsToggle(element).Current.ToggleState;

	/// <summary>Flips a toggle once.</summary>
	public static void Toggle(this AutomationElement element) => WpfActions.AsToggle(element).Toggle();

	/// <summary>Turns a check box or toggle on.</summary>
	public static void Check(this AutomationElement element) => WpfActions.Check(element);

	/// <summary>Turns a check box or toggle off.</summary>
	public static void Uncheck(this AutomationElement element) => WpfActions.Uncheck(element);

	/// <summary>Selects a list, tab, tree or navigation item through the SelectionItem pattern.</summary>
	public static void Select(this AutomationElement element) => WpfActions.Select(element);

	public static void Expand(this AutomationElement element) => WpfActions.Expand(element);

	public static void Collapse(this AutomationElement element) => WpfActions.Collapse(element);

	/// <summary>Sets a slider, progress bar or other range control through the RangeValue pattern.</summary>
	public static void SetValue(this AutomationElement element, double value) =>
		WpfActions.AsRangeValue(element).SetValue(value);

	/// <summary>The current RangeValue of a slider or progress bar.</summary>
	public static double GetValue(this AutomationElement element) => WpfActions.AsRangeValue(element).Current.Value;

	/// <summary>Scrolls the element through the Scroll pattern by a page or a line, per axis.</summary>
	public static void Scroll(this AutomationElement element, ScrollAmount horizontal, ScrollAmount vertical)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		((ScrollPattern)element.GetCurrentPattern(ScrollPattern.Pattern)).Scroll(horizontal, vertical);
	}

	/// <summary>Scrolls the element to a position, as a percentage (0 to 100) per axis.</summary>
	public static void ScrollTo(this AutomationElement element, double horizontalPercent, double verticalPercent)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		((ScrollPattern)element.GetCurrentPattern(ScrollPattern.Pattern))
			.SetScrollPercent(horizontalPercent, verticalPercent);
	}
}
