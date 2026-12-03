using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Two value layers around the local value: the style layer below it (what a <c>Style</c> sets) and the animation
/// overlay above it (storyboards and visual state setters). Effective value: overlay, local, style, default.
/// </summary>
public partial class DependencyObject
{
	Dictionary<DependencyProperty, object?>? _style;
	List<Overlay>? _overlay;

	/// <summary>Sets a style-layer value; a local value stays on top of it.</summary>
	internal void SetStyleValue(DependencyProperty dp, object? value)
	{
		if (!dp.IsValid(value))
			throw new System.ArgumentException(
				$"Cannot assign a {value?.GetType().Name ?? "null"} to {dp}, which is a {dp.PropertyType.Name}.");
		object? old = Effective(dp);
		(_style ??= new Dictionary<DependencyProperty, object?>())[dp] = value;
		Changed(dp, old, Effective(dp));
	}

	internal void ClearStyleValue(DependencyProperty dp)
	{
		if (_style == null || !_style.ContainsKey(dp))
			return;
		object? old = Effective(dp);
		_style.Remove(dp);
		Changed(dp, old, Effective(dp));
	}

	/// <summary>Sets what <paramref name="owner"/> (a running storyboard or a visual state) holds on <paramref name="dp"/>.</summary>
	internal void SetOverlayValue(DependencyProperty dp, object owner, object? value)
	{
		object? old = Effective(dp);
		_overlay ??= new List<Overlay>();
		int index = _overlay.FindIndex(o => o.Property == dp && ReferenceEquals(o.Owner, owner));
		if (index >= 0)
			_overlay.RemoveAt(index);
		_overlay.Add(new Overlay(dp, owner, value));
		Changed(dp, old, Effective(dp));
	}

	internal void ClearOverlayValue(DependencyProperty dp, object owner)
	{
		if (_overlay == null)
			return;
		int index = _overlay.FindIndex(o => o.Property == dp && ReferenceEquals(o.Owner, owner));
		if (index < 0)
			return;
		object? old = Effective(dp);
		_overlay.RemoveAt(index);
		Changed(dp, old, Effective(dp));
	}

	/// <summary>True when something animates <paramref name="dp"/>; the newest holder wins.</summary>
	internal bool TryGetOverlay(DependencyProperty dp, out object? value)
	{
		if (_overlay != null)
		{
			for (int i = _overlay.Count - 1; i >= 0; i--)
			{
				if (_overlay[i].Property == dp)
				{
					value = _overlay[i].Value;
					return true;
				}
			}
		}
		value = null;
		return false;
	}

	/// <summary>The value the property has when no animation holds it.</summary>
	internal object? GetBaseValue(DependencyProperty dp) => BaseValue(dp);

	sealed class Overlay
	{
		public Overlay(DependencyProperty property, object owner, object? value)
		{
			Property = property;
			Owner = owner;
			Value = value;
		}

		public DependencyProperty Property { get; }

		public object Owner { get; }

		public object? Value { get; }
	}
}
