using System;
using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>
/// The entry points of the generated code for <c>x:Load="False"</c> and <c>x:DeferLoadStrategy="Lazy"</c>. Not part of
/// the WinUI API (hidden, and exempt from the conformance test through <see cref="GtkGeneratedHookAttribute"/>): the
/// real framework keeps the deferred definition itself.
/// </summary>
[GtkGeneratedHook]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class GtkDeferredRuntime
{
	static readonly ConditionalWeakTable<FrameworkElement, GtkDeferredHandle> _handles = new();

	/// <summary>
	/// The collapsed element that holds the slot of a deferred element. <paramref name="factory"/> builds the element
	/// (and assigns its field), <paramref name="clear"/> resets the field when the element is unloaded and
	/// <paramref name="realized"/> runs after the element has replaced the placeholder.
	/// </summary>
	public static FrameworkElement CreatePlaceholder(
		string name, Func<FrameworkElement> factory, Action clear, Action? realized)
	{
		if (name == null) throw new ArgumentNullException(nameof(name));
		if (factory == null) throw new ArgumentNullException(nameof(factory));
		if (clear == null) throw new ArgumentNullException(nameof(clear));
		var placeholder = new Border { Name = name, Visibility = Visibility.Collapsed };
		var handle = new GtkDeferredHandle(placeholder, factory, clear, realized);
		_handles.Add(placeholder, handle);
		return placeholder;
	}

	/// <summary>The load switch of a placeholder, the target of a bound <c>x:Load</c>.</summary>
	public static GtkDeferredHandle HandleOf(FrameworkElement placeholder)
	{
		if (placeholder == null) throw new ArgumentNullException(nameof(placeholder));
		return _handles.TryGetValue(placeholder, out var handle)
			? handle
			: throw new ArgumentException("The element is not a deferred placeholder.", nameof(placeholder));
	}

	/// <summary>Realizes <paramref name="element"/> when it is a placeholder; otherwise returns it.</summary>
	internal static FrameworkElement Realize(FrameworkElement element)
	{
		return _handles.TryGetValue(element, out var handle) && !handle.IsLoaded ? handle.Load() : element;
	}

	/// <summary>Unloads <paramref name="element"/> when it was realized from a deferred definition.</summary>
	internal static bool TryUnload(FrameworkElement element)
	{
		if (!_handles.TryGetValue(element, out var handle) || !handle.IsLoaded)
			return false;
		handle.Unload();
		return true;
	}

	/// <summary>True for the collapsed stand-in of a deferred element that has not been realized.</summary>
	internal static bool IsPlaceholder(FrameworkElement element) =>
		_handles.TryGetValue(element, out var handle) && !handle.IsLoaded;

	internal static void Register(FrameworkElement real, GtkDeferredHandle handle) => _handles.AddOrUpdate(real, handle);

	internal static void Forget(FrameworkElement real) => _handles.Remove(real);
}

/// <summary>Switches a deferred element on and off. Hidden; see <see cref="GtkDeferredRuntime"/>.</summary>
[GtkGeneratedHook]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class GtkDeferredHandle
{
	readonly FrameworkElement _placeholder;
	readonly Func<FrameworkElement> _factory;
	readonly Action _clear;
	readonly Action? _realized;
	FrameworkElement? _element;

	internal GtkDeferredHandle(FrameworkElement placeholder, Func<FrameworkElement> factory, Action clear, Action? realized)
	{
		_placeholder = placeholder;
		_factory = factory;
		_clear = clear;
		_realized = realized;
	}

	/// <summary>Whether the element exists; setting it realizes or unloads the element.</summary>
	public bool IsLoaded
	{
		get => _element != null;
		set
		{
			// A bound x:Load nested in a deferred element is applied while that element is built, before its placeholder
			// has a parent; the binding update that follows the outer realization loads it.
			if (!value) Unload();
			else if (_placeholder.Parent != null) Load();
		}
	}

	internal FrameworkElement Load()
	{
		if (_element != null) return _element;
		var element = _factory();
		_element = element;
		XamlMarkupHelper.TryReplace(_placeholder, element);
		GtkDeferredRuntime.Register(element, this);
		_realized?.Invoke();
		BindingExpression.ReResolveNamed();
		return element;
	}

	internal void Unload()
	{
		var element = _element;
		if (element == null) return;
		_element = null;
		XamlMarkupHelper.TryReplace(element, _placeholder);
		GtkDeferredRuntime.Forget(element);
		_clear();
		BindingExpression.ReResolveNamed();
	}
}
