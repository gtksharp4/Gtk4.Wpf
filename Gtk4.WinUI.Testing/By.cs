using System;
using System.Linq;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using Microsoft.UI.Xaml;
using Condition = System.Windows.Automation.Condition;
using WpfBy = Gtk4.Wpf.Testing.By;

namespace Gtk4.WinUI.Testing;

/// <summary>
/// A locator for a WinUI app: a UI Automation condition (shared with the WPF driver's <c>By</c>) and, for the
/// WinUI-only ones such as <see cref="Type{T}"/>, a test on the WinUI element behind the automation element.
/// </summary>
public sealed class By
{
	readonly Func<AutomationElement, bool>? _predicate;

	By(Condition condition, string description, Func<AutomationElement, bool>? predicate = null)
	{
		Condition = condition;
		Description = description;
		_predicate = predicate;
	}

	/// <summary>The condition handed to <c>FindAll</c>; the whole subtree when the locator is a predicate.</summary>
	public Condition Condition { get; }

	/// <summary>Human-readable form, for example <c>AutomationId == "Ok"</c>.</summary>
	public string Description { get; }

	public override string ToString() => Description;

	/// <summary>Matches <c>AutomationProperties.AutomationId</c> (or the element's <c>x:Name</c>).</summary>
	public static By AutomationId(string id) => From(WpfBy.AutomationId(id));

	/// <summary>Matches the accessible name.</summary>
	public static By Name(string name, bool ignoreCase = false) => From(WpfBy.Name(name, ignoreCase));

	/// <summary>Matches the UIA control type.</summary>
	public static By ControlType(ControlType type) => From(WpfBy.ControlType(type));

	/// <summary>Matches the UIA class name (the element's type name).</summary>
	public static By ClassName(string className) => From(WpfBy.ClassName(className));

	/// <summary>Matches elements that are a <typeparamref name="T"/> (derived types included).</summary>
	public static By Type<T>() where T : UIElement => Type(typeof(T));

	/// <summary>Matches elements that are a <paramref name="type"/> (derived types included).</summary>
	public static By Type(Type type)
	{
		if (type == null) throw new ArgumentNullException(nameof(type));
		return new By(Condition.TrueCondition, "Type is " + type.Name, e => type.IsInstanceOfType(OwnerOf(e)));
	}

	/// <summary>Matches elements every locator matches.</summary>
	public static By AllOf(params By[] locators)
	{
		Validate(locators);
		var predicates = locators.Where(l => l._predicate != null).Select(l => l._predicate!).ToArray();
		return new By(locators.Length == 1 ? locators[0].Condition
			: new AndCondition(locators.Select(l => l.Condition).ToArray()),
			string.Join(" AND ", locators.Select(l => l.Description)),
			predicates.Length == 0 ? null : e => predicates.All(p => p(e)));
	}

	/// <summary>Matches elements any locator matches. Only for locators without a WinUI type test.</summary>
	public static By AnyOf(params By[] locators)
	{
		Validate(locators);
		if (locators.Any(l => l._predicate != null))
			throw new NotSupportedException("AnyOf cannot combine a Type locator.");
		return new By(locators.Length == 1 ? locators[0].Condition
			: new OrCondition(locators.Select(l => l.Condition).ToArray()),
			"(" + string.Join(" OR ", locators.Select(l => l.Description)) + ")");
	}

	/// <summary>Narrows this locator: the element must also match <paramref name="other"/>.</summary>
	public By And(By other) => AllOf(this, other);

	internal bool Matches(AutomationElement element) => _predicate == null || _predicate(element);

	/// <summary>The WinUI element behind an automation element, or <c>null</c> (a template part, a bridge-less node).</summary>
	internal static UIElement? OwnerOf(AutomationElement element) =>
		element.Peer is UIElementAutomationPeer peer ? UIElement.OwnerOf(peer.Owner) : null;

	static By From(WpfBy by) => new By(by.Condition, by.Description);

	static void Validate(By[] locators)
	{
		if (locators == null || locators.Length == 0 || locators.Any(l => l == null))
			throw new ArgumentException("At least one locator is required.", nameof(locators));
	}
}
