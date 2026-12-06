using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The default styles of the stock controls (what <c>generic.xaml</c> is in WinUI), found through the control's type or
/// its <c>DefaultStyleKey</c>. A style is registered as a factory and built once, on first use. A default style sits
/// under the implicit and the local style of an element: those replace the properties they set, the rest (the template
/// among them) stays. Setter values may be <see cref="ThemeRef"/>s, resolved for the element's theme.
/// </summary>
static class GenericStyles
{
	static readonly object Gate = new object();
	static readonly Dictionary<Type, Func<Style>> Factories = new Dictionary<Type, Func<Style>>();
	static readonly Dictionary<Type, Style> Built = new Dictionary<Type, Style>();
	static bool _discovered;

	/// <summary>
	/// Registers the default style of <paramref name="controlType"/>. A type has exactly one default style: a second
	/// registration throws, because which provider ran last would otherwise decide the style silently.
	/// </summary>
	public static void Register(Type controlType, Func<Style> factory)
	{
		lock (Gate)
		{
			if (Factories.ContainsKey(controlType))
				throw new InvalidOperationException(
					$"The default style of {controlType.FullName} is registered twice; a type has one default style.");
			Factories[controlType] = factory;
			Built.Remove(controlType);
		}
	}

	/// <summary>The control types that have a default style, after every provider has registered.</summary>
	internal static IReadOnlyCollection<Type> RegisteredTypes()
	{
		lock (Gate)
		{
			Discover();
			return new List<Type>(Factories.Keys);
		}
	}

	/// <summary>
	/// The default style of <paramref name="element"/>: its default style key, else its type, then the base types up to
	/// the first stock control.
	/// </summary>
	public static Style? FindFor(FrameworkElement element)
	{
		if (element is not Control control)
			return null;
		// An explicit DefaultStyleKey names the style; no base type is tried. Without one, a user subclass
		// inherits the style of the stock control it derives from. A stock control has its own style or none
		// (in WinUI each stock control sets its own key), so the walk stops at the first type of this assembly.
		if (control.DefaultStyleKeyCore is Type key)
			return Get(key);
		var layer = typeof(GenericStyles).Assembly;
		for (var type = control.GetType(); type != null && type != typeof(object); type = type.BaseType)
		{
			var style = Get(type);
			if (style != null || type.Assembly == layer)
				return style;
		}
		return null;
	}

	static Style? Get(Type type)
	{
		lock (Gate)
		{
			Discover();
			if (Built.TryGetValue(type, out var built))
				return built;
			if (!Factories.TryGetValue(type, out var factory))
				return null;
			var style = factory();
			style.Seal();
			Built[type] = style;
			return style;
		}
	}

	// Each lane that ships default styles puts them in a static class marked [GenericStyleProvider] with a static
	// Register() method; the classes are found once, here, so that no shared file lists them.
	static void Discover()
	{
		if (_discovered)
			return;
		_discovered = true;
		foreach (var type in typeof(GenericStyles).Assembly.GetTypes())
			if (type.GetCustomAttribute<GenericStyleProviderAttribute>() != null)
			{
				try
				{
					type.GetMethod("Register", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
						?.Invoke(null, null);
				}
				catch (TargetInvocationException e) when (e.InnerException != null)
				{
					global::System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
				}
			}
	}

	/// <summary>The dependency property <paramref name="name"/>Property of <paramref name="type"/> or a base type, else null.</summary>
	public static DependencyProperty? FindProperty(Type type, string name)
	{
		for (var t = type; t != null; t = t.BaseType)
			if (t.GetProperty(name + "Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
				?.GetValue(null) is DependencyProperty dp)
				return dp;
		return null;
	}
}

/// <summary>A <c>{ThemeResource Key}</c> inside a default style or visual state: resolved for the element's theme.</summary>
sealed class ThemeRef
{
	public ThemeRef(string key)
	{
		Key = key;
	}

	public string Key { get; }

	public object? Resolve(FrameworkElement element) => FluentControlResources.Resolve(Key, element);
}

/// <summary>Marks a static class with a static <c>Register()</c> method that registers default styles in <see cref="GenericStyles"/>.</summary>
[AttributeUsage(AttributeTargets.Class)]
sealed class GenericStyleProviderAttribute : Attribute
{
}
