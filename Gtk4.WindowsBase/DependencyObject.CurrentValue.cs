using System;
using System.Collections.Generic;

namespace System.Windows;

public partial class DependencyObject
{
	// SetCurrentValue entries: the effective value for a property while its base value source (local, trigger,
	// dynamic resource, style or inherited) is left untouched. An entry is dropped when that source changes.
	// Sits below animation and above every base layer; ReadLocalValue and the value source ignore it.
	Dictionary<DependencyProperty, object?>? _currentValues;

	// The base layers, lowest to highest precedence.
	enum BaseLayer { Inherited, Style, DynamicResource, Trigger, Local }

	bool HasBaseLayerAbove(DependencyProperty dp, BaseLayer layer)
	{
		if (layer < BaseLayer.Style && _styleValues.ContainsKey(dp)) return true;
		if (layer < BaseLayer.Local && _localValues.ContainsKey(dp)) return true;
		if (layer < BaseLayer.Trigger && !ReferenceEquals(GetTopTriggerValue(dp), DependencyProperty.UnsetValue))
			return true;
		return layer < BaseLayer.DynamicResource && _dynResValues.ContainsKey(dp);
	}

	// Drops the current value of dp when the given base layer is the one that supplies its base value.
	// Call after the old effective value was read and before the layer is changed.
	bool DropCurrentValue(DependencyProperty dp, BaseLayer layer)
	{
		if (_currentValues == null || !_currentValues.ContainsKey(dp) || HasBaseLayerAbove(dp, layer)) return false;
		_currentValues.Remove(dp);
		return true;
	}

	/// <summary>
	/// Sets the effective value of the property without changing where its base value comes from: unlike SetValue
	/// it does not detach a resource reference (<c>SetResourceReference</c>) that feeds the property, does not
	/// create a local value (<see cref="ReadLocalValue"/> is unchanged) and does not outrank a style or trigger
	/// forever: the value is discarded when the base value (local, trigger, dynamic resource, style or
	/// inherited) changes, and by <see cref="ClearValue"/>.
	/// </summary>
	public void SetCurrentValue(DependencyProperty dp, object? value)
	{
		if (dp == null) throw new ArgumentNullException(nameof(dp));
		if (dp.IsReadOnly) throw new InvalidOperationException(
			$"DependencyProperty '{dp.Name}' is read-only. Use SetValue(DependencyPropertyKey, value).");
		if (ReferenceEquals(value, DependencyProperty.UnsetValue)) { ClearValue(dp); return; }
		dp.ThrowIfInvalid(value);
		OnBeforeSetValue(dp);
		var oldEffective = ResolveEffectiveValue(dp);
		object? previous = null;
		bool hadCurrent = _currentValues != null && _currentValues.TryGetValue(dp, out previous);
		(_currentValues ??= new Dictionary<DependencyProperty, object?>())[dp] = value;
		// A throwing coerce callback stores nothing (WPF).
		try { RecomputeCoerced(dp); }
		catch
		{
			if (hadCurrent) _currentValues[dp] = previous;
			else _currentValues.Remove(dp);
			RecomputeCoerced(dp);
			throw;
		}
		FireChangeIfDifferent(dp, oldEffective, ResolveEffectiveValue(dp));
		NotifyValueSource(dp);
	}
}
