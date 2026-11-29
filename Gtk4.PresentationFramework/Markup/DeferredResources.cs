using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Windows.Markup;

/// <summary>
/// <c>{DynamicResource K}</c> on a property of a non-FrameworkElement object (typically a brush's Color inside a
/// Setter.Value) whose key does not resolve when the markup is built. The pair is remembered on the object and
/// resolved once when a Setter applies the value to an element, as template bodies already behave. Limits: one-shot
/// (not live on a theme switch) and top-level only (a nested freezable keeps its default).
/// </summary>
static class DeferredResources
{
	static readonly ConditionalWeakTable<DependencyObject, List<KeyValuePair<DependencyProperty, object>>> _pending =
		new ConditionalWeakTable<DependencyObject, List<KeyValuePair<DependencyProperty, object>>>();

	internal static void Record(DependencyObject owner, DependencyProperty dp, object key) =>
		_pending.GetOrCreateValue(owner).Add(new KeyValuePair<DependencyProperty, object>(dp, key));

	/// <summary>
	/// Returns a clone of <paramref name="value"/> with each deferred key resolved through <paramref name="target"/>,
	/// or <paramref name="value"/> itself when it carries no deferred keys or none of them resolves.
	/// </summary>
	internal static object? Resolve(object? value, FrameworkElement target)
	{
		if (value is not Freezable source || !_pending.TryGetValue(source, out var list)) return value;
		Freezable? clone = null;
		foreach (var pair in list)
		{
			object? resolved;
			try { resolved = target.FindResource(pair.Value); }
			catch (InvalidOperationException) { continue; }
			if (resolved == null) continue;
			clone ??= source.Clone();
			clone.SetValue(pair.Key, resolved);
		}
		return clone ?? value;
	}
}
