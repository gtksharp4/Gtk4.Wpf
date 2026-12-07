using System;
using System.Collections.Generic;
using Microsoft.UI.Dispatching;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The WinUI property store: a local value over the registered default, no coercion. A change callback fires only
/// when the effective value really changes.
/// </summary>
public partial class DependencyObject
{
	Dictionary<DependencyProperty, object?>? _local;
	Dictionary<DependencyProperty, object?>? _defaults;
	List<Watch>? _watches;
	long _nextToken;

	protected DependencyObject()
	{
	}

	readonly DispatcherQueue? _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

	public DispatcherQueue DispatcherQueue => _dispatcherQueue!;

	public object GetValue(DependencyProperty dp)
	{
		if (dp == null) throw new ArgumentNullException(nameof(dp));
		return Effective(dp)!;
	}

	public void SetValue(DependencyProperty dp, object value)
	{
		if (dp == null) throw new ArgumentNullException(nameof(dp));
		if (ReferenceEquals(value, DependencyProperty.UnsetValue))
		{
			ClearValue(dp);
			return;
		}
		if (!dp.IsValid(value))
			throw new ArgumentException(
				$"Cannot assign a {value?.GetType().Name ?? "null"} to {dp}, which is a {dp.PropertyType.Name}.");
		if (TryGetComputed(dp, out _))
			throw new ArgumentException($"{dp} is read-only.");
		object? old = Effective(dp);
		(_local ??= new Dictionary<DependencyProperty, object?>())[dp] = value;
		// The effective value: a held overlay (a visual state, a storyboard) stays on top of the new local value.
		Changed(dp, old, Effective(dp));
	}

	public void ClearValue(DependencyProperty dp)
	{
		if (dp == null) throw new ArgumentNullException(nameof(dp));
		if (_local == null || !_local.ContainsKey(dp))
			return;
		object? old = Effective(dp);
		_local.Remove(dp);
		Changed(dp, old, Effective(dp));
	}

	public object ReadLocalValue(DependencyProperty dp)
	{
		if (dp == null) throw new ArgumentNullException(nameof(dp));
		return _local != null && _local.TryGetValue(dp, out var value) ? value! : DependencyProperty.UnsetValue;
	}

	public object GetAnimationBaseValue(DependencyProperty dp) => BaseValue(dp)!;

	public long RegisterPropertyChangedCallback(DependencyProperty dp, DependencyPropertyChangedCallback callback)
	{
		if (dp == null) throw new ArgumentNullException(nameof(dp));
		if (callback == null) throw new ArgumentNullException(nameof(callback));
		long token = ++_nextToken;
		(_watches ??= new List<Watch>()).Add(new Watch(token, dp, callback));
		OnWatchRegistered(dp);
		return token;
	}

	public void UnregisterPropertyChangedCallback(DependencyProperty dp, long token) =>
		_watches?.RemoveAll(w => w.Token == token && w.Property == dp);

	/// <summary>True when a local value is set (not the default).</summary>
	internal bool HasLocalValue(DependencyProperty dp) => _local != null && _local.ContainsKey(dp);

	/// <summary>Called after the effective value of <paramref name="dp"/> changed; the callbacks have not run yet.</summary>
	internal virtual void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
	}

	object? Effective(DependencyProperty dp) =>
		TryGetComputed(dp, out var computed) ? computed : TryGetOverlay(dp, out var overlay) ? overlay : BaseValue(dp);

	/// <summary>
	/// A read-only property whose value the element computes from its engine state (ActualWidth, FocusState): true
	/// with the live value. Such a property cannot be set; <see cref="RaiseComputedChanged"/> tells watchers.
	/// </summary>
	internal virtual bool TryGetComputed(DependencyProperty dp, out object? value)
	{
		value = null;
		return false;
	}

	/// <summary>A watcher was added for <paramref name="dp"/>: a computed property starts watching its source here.</summary>
	internal virtual void OnWatchRegistered(DependencyProperty dp)
	{
	}

	/// <summary>Raises the property-changed callbacks of a computed property whose value moved.</summary>
	internal void RaiseComputedChanged(DependencyProperty dp, object? oldValue, object? newValue) =>
		Changed(dp, oldValue, newValue);

	/// <summary>The value below the animation overlay: local, then style, then the default.</summary>
	object? BaseValue(DependencyProperty dp)
	{
		if (_local != null && _local.TryGetValue(dp, out var value))
			return value;
		if (_style != null && _style.TryGetValue(dp, out var styled))
			return styled;
		_defaults ??= new Dictionary<DependencyProperty, object?>();
		if (!_defaults.TryGetValue(dp, out var def))
			_defaults[dp] = def = dp.DefaultFor(this);
		return def;
	}

	void Changed(DependencyProperty dp, object? old, object? now)
	{
		if (Equals(old, now))
			return;
		OnPropertyChangedCore(dp, old, now);
		dp.Metadata.ChangedCallback?.Invoke(
			this, new DependencyPropertyChangedEventArgs(dp, old!, now!));
		if (_watches == null)
			return;
		foreach (var watch in _watches.ToArray())
			if (watch.Property == dp)
				watch.Callback(this, dp);
	}

	sealed class Watch
	{
		public Watch(long token, DependencyProperty property, DependencyPropertyChangedCallback callback)
		{
			Token = token;
			Property = property;
			Callback = callback;
		}

		public long Token { get; }

		public DependencyProperty Property { get; }

		public DependencyPropertyChangedCallback Callback { get; }
	}
}
