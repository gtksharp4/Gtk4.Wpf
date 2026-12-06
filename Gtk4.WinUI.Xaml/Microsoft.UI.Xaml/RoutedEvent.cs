using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The identifier of a routed event, as returned by the static <c>UIElement.*Event</c> properties and taken by
/// <see cref="UIElement.AddHandler"/>. It carries no routing of its own: adding a handler subscribes to the
/// element's existing CLR event, so a handler added with it sees exactly what the event sees.
/// </summary>
public sealed class RoutedEvent : IEquatable<RoutedEvent>
{
	static readonly Dictionary<string, RoutedEvent> _registry = new Dictionary<string, RoutedEvent>(StringComparer.Ordinal);

	readonly Action<UIElement, Delegate> _add;
	readonly Action<UIElement, Delegate> _remove;

	internal RoutedEvent(
		string name, Type handlerType, Action<UIElement, Delegate> add, Action<UIElement, Delegate> remove,
		Action<UIElement>? hookHandledToo = null)
	{
		Name = name;
		HandlerType = handlerType;
		_add = add;
		_remove = remove;
		HookHandledToo = hookHandledToo;
		lock (_registry)
			_registry[name] = this;
	}

	internal string Name { get; }

	/// <summary>The delegate type a handler of the event must have.</summary>
	internal Type HandlerType { get; }

	/// <summary>
	/// Subscribes the element's peers so handlers added with handledEventsToo see handled events; null when the
	/// event reaches an element only once, where a handler added with handledEventsToo is an ordinary handler.
	/// </summary>
	internal Action<UIElement>? HookHandledToo { get; }

	internal void Add(UIElement element, Delegate handler) => _add(element, handler);

	internal void Remove(UIElement element, Delegate handler) => _remove(element, handler);

	/// <summary>The event named <paramref name="name"/> ("PointerPressed", "Loaded"), or null.</summary>
	internal static RoutedEvent? Find(string name)
	{
		// The statics of UIElement and FrameworkElement register the events when their types initialize.
		RuntimeHelpers.RunClassConstructor(typeof(FrameworkElement).TypeHandle);
		lock (_registry)
			return _registry.TryGetValue(name, out var found) ? found : null;
	}

	public bool Equals(RoutedEvent? other) => ReferenceEquals(this, other);

	public override bool Equals(object? obj) => ReferenceEquals(this, obj);

	public override int GetHashCode() => RuntimeHelpers.GetHashCode(this);

	public override string ToString() => Name;
}
