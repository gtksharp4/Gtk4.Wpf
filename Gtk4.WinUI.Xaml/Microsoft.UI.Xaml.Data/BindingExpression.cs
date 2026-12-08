using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace Microsoft.UI.Xaml.Data;

public class BindingExpressionBase
{
	internal BindingExpressionBase()
	{
	}
}

/// <summary>The live link between a <see cref="Binding"/>, its target property and its source.</summary>
public class BindingExpression : BindingExpressionBase
{
	readonly DependencyObject _target;
	readonly Binding _binding;
	readonly BindingPath _path;
	readonly List<Action> _unsubscribe = new List<Action>();
	long _targetToken;
	Action? _detachFocus;
	bool _disposed;
	bool _oneTimeDone;
	bool _pushing;
	bool _dirty;
	object? _dataItem;

	static readonly List<WeakReference<BindingExpression>> _named = new List<WeakReference<BindingExpression>>();
	static int _namedPruneAt = 64;

	/// <summary>The ElementName bindings the registry tracks (live and not yet pruned); for tests.</summary>
	internal static int NamedRegistryCount => _named.Count;

	/// <summary>Drops collected and disposed entries; runs only when the list has doubled, so it is amortized O(1).</summary>
	internal static void PruneNamed()
	{
		_named.RemoveAll(w => !w.TryGetTarget(out var e) || e._disposed);
		_namedPruneAt = Math.Max(64, _named.Count * 2);
	}

	/// <summary>
	/// An element was realized or unloaded (<c>x:Load</c>): the ElementName bindings whose name now finds another
	/// element resolve again, as they do in WinUI when a deferred element is created.
	/// </summary>
	internal static void ReResolveNamed()
	{
		for (int i = _named.Count - 1; i >= 0; i--)
		{
			if (!_named[i].TryGetTarget(out var expression) || expression._disposed)
			{
				_named.RemoveAt(i);
				continue;
			}
			if (!ReferenceEquals(expression.ResolveSource(), expression._dataItem))
				expression.Refresh();
		}
	}

	internal BindingExpression(DependencyObject target, DependencyProperty property, Binding binding)
	{
		_target = target;
		Property = property;
		_binding = binding;
		_path = BindingPath.Parse(binding.Path?.Path);
		if (!string.IsNullOrEmpty(binding.ElementName))
		{
			if (_named.Count >= _namedPruneAt)
				PruneNamed();
			_named.Add(new WeakReference<BindingExpression>(this));
		}
	}

	internal DependencyProperty Property { get; }

	/// <summary>True for a binding a Style owns: it writes the style layer, below any local value.</summary>
	internal bool StyleLayer { get; set; }

	/// <summary>The data item the binding resolved its source from (the DataContext, Source or named element).</summary>
	public object DataItem => _dataItem!;

	public Binding ParentBinding => _binding;

	/// <summary>Sends the target value to the source (TwoWay and Explicit bindings).</summary>
	public void UpdateSource()
	{
		if (_disposed || _binding.Mode != BindingMode.TwoWay)
			return;
		WriteBack();
	}

	internal void Dispose()
	{
		_disposed = true;
		Unsubscribe();
		if (_targetToken != 0)
			_target.UnregisterPropertyChangedCallback(Property, _targetToken);
		_targetToken = 0;
		_detachFocus?.Invoke();
		_detachFocus = null;
	}

	internal void Start()
	{
		if (_binding.Mode == BindingMode.TwoWay && _binding.UpdateSourceTrigger != UpdateSourceTrigger.Explicit)
		{
			if (LostFocusTrigger.Applies(_target, Property, _binding.UpdateSourceTrigger))
			{
				_targetToken = _target.RegisterPropertyChangedCallback(Property, (o, p) => _dirty |= !_pushing);
				_detachFocus = LostFocusTrigger.Attach((UIElement)_target, WriteBackIfDirty);
			}
			else
				_targetToken = _target.RegisterPropertyChangedCallback(Property, (o, p) => OnTargetChanged());
		}
		Refresh();
	}

	internal void Refresh()
	{
		if (_disposed || (_binding.Mode == BindingMode.OneTime && _oneTimeDone))
			return;
		Unsubscribe();
		bool resolved = TryResolve(out object? value);
		if (resolved && _binding.Mode == BindingMode.OneTime)
			_oneTimeDone = true;
		Push(resolved, value);
	}

	void Unsubscribe()
	{
		foreach (var undo in _unsubscribe)
			undo();
		_unsubscribe.Clear();
	}

	void OnTargetChanged()
	{
		if (_pushing || _disposed)
			return;
		WriteBack();
	}

	object? ResolveSource()
	{
		if (_binding.Source != null) return _binding.Source;
		if (!string.IsNullOrEmpty(_binding.ElementName))
		{
			DependencyObject? node = _target;
			while (node is FrameworkElement fe && fe.ParentCore != null)
				node = fe.ParentCore;
			return node != null ? FrameworkElement.FindNameIn(node, _binding.ElementName) : null;
		}
		if (_binding.RelativeSource != null)
			return _binding.RelativeSource.Mode == RelativeSourceMode.Self ? _target
				: _binding.RelativeSource.Mode == RelativeSourceMode.TemplatedParent
					? (_target as FrameworkElement)?.TemplatedParentCore : null;
		// A binding on DataContext itself resolves against the parent's DataContext.
		DependencyObject? start = _target;
		if (Property == FrameworkElement.DataContextProperty)
			start = (_target as FrameworkElement)?.ParentCore;
		return FrameworkElement.ResolveDataContext(start);
	}

	bool TryResolve(out object? value)
	{
		object? current = ResolveSource();
		_dataItem = current;
		value = null;
		if (_path.IsEmpty)
		{
			Watch(current, null);
			value = current;
			return current != null;
		}
		foreach (var segment in _path.Segments)
		{
			if (current == null)
				return false;
			Watch(current, segment);
			object failedOwner = current;
			if (!BindingPath.TryRead(current, segment, out current))
			{
				BindingFailures.Report(_target, Property, _binding, segment, failedOwner);
				return false;
			}
		}
		value = current;
		return true;
	}

	void Watch(object? source, BindingPath.Segment? segment)
	{
		if (source == null || _binding.Mode == BindingMode.OneTime)
			return;
		string? name = segment?.Name;
		if (source is INotifyPropertyChanged notify)
		{
			PropertyChangedEventHandler handler = (s, e) =>
			{
				if (string.IsNullOrEmpty(e.PropertyName) || name == null || e.PropertyName == name
					|| (segment!.IsIndexer && e.PropertyName == "Item[]"))
					Refresh();
			};
			notify.PropertyChanged += handler;
			_unsubscribe.Add(() => notify.PropertyChanged -= handler);
		}
		else if (source is DependencyObject dobj && name != null)
		{
			var dpProperty = source.GetType().GetProperty(
				name + "Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
			if (dpProperty?.GetValue(null) is DependencyProperty dp)
			{
				long token = dobj.RegisterPropertyChangedCallback(dp, (o, p) => Refresh());
				_unsubscribe.Add(() => dobj.UnregisterPropertyChangedCallback(dp, token));
			}
		}
		if (segment is { IsIndexer: true } && source is INotifyCollectionChanged collection)
		{
			NotifyCollectionChangedEventHandler changed = (s, e) => Refresh();
			collection.CollectionChanged += changed;
			_unsubscribe.Add(() => collection.CollectionChanged -= changed);
		}
	}

	string Language => _binding.ConverterLanguage ?? CultureInfo.CurrentUICulture.Name;

	void Push(bool resolved, object? value)
	{
		object? result;
		if (!resolved)
		{
			if (_binding.FallbackValue == DependencyProperty.UnsetValue)
				return;
			result = _binding.FallbackValue;
		}
		else
		{
			if (_binding.Converter != null)
				value = _binding.Converter.Convert(value!, Property.PropertyType, _binding.ConverterParameter, Language);
			if (value == null && _binding.TargetNullValue != DependencyProperty.UnsetValue)
				value = _binding.TargetNullValue;
			result = value;
		}
		bool was = _pushing;
		_pushing = true;
		try
		{
			if (result == null && Property.PropertyType.IsValueType && Nullable.GetUnderlyingType(Property.PropertyType) == null)
				ClearTarget();
			else
				SetTarget(BindingPath.Coerce(Property.PropertyType, result)!);
		}
		catch (Exception ex) when (ex is Markup.XamlParseException or ArgumentException or InvalidCastException
			or FormatException)
		{
			if (_binding.FallbackValue != DependencyProperty.UnsetValue)
				SetTarget(_binding.FallbackValue);
		}
		finally
		{
			_pushing = was;
		}
	}

	void SetTarget(object? value)
	{
		if (StyleLayer)
			_target.SetStyleValue(Property, value);
		else
			_target.SetValue(Property, value!);
	}

	void ClearTarget()
	{
		if (StyleLayer)
			_target.ClearStyleValue(Property);
		else
			_target.ClearValue(Property);
	}

	void WriteBackIfDirty()
	{
		if (_dirty)
			WriteBack();
	}

	void WriteBack()
	{
		_dirty = false;
		object? owner = ResolveSource();
		if (owner == null)
			return;
		var segments = _path.Segments;
		if (segments.Count == 0)
			return;
		for (int i = 0; i < segments.Count - 1; i++)
			if (!BindingPath.TryRead(owner!, segments[i], out owner) || owner == null)
				return;
		var last = segments[segments.Count - 1];
		Type? type = BindingPath.WriteType(owner!, last);
		if (type == null)
			return;
		object? value = _target.GetValue(Property);
		if (_binding.TargetNullValue != DependencyProperty.UnsetValue && Equals(value, _binding.TargetNullValue))
			value = null;
		try
		{
			if (_binding.Converter != null)
				value = _binding.Converter.ConvertBack(value!, type, _binding.ConverterParameter, Language);
			BindingPath.TryWrite(owner!, last, value, BindingPath.Coerce);
		}
		catch (Exception ex) when (ex is Markup.XamlParseException or ArgumentException or InvalidCastException
			or FormatException or OverflowException or TargetInvocationException)
		{
			// A value the source cannot take leaves the source unchanged, as WinUI does.
		}
	}
}
