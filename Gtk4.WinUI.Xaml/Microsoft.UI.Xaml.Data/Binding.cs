using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Markup;

namespace Microsoft.UI.Xaml.Data;

public enum BindingMode
{
	OneWay = 1,
	OneTime = 2,
	TwoWay = 3,
}

public enum UpdateSourceTrigger
{
	Default = 0,
	PropertyChanged = 1,
	Explicit = 2,
	LostFocus = 3,
}

public interface IValueConverter
{
	object Convert(object value, Type targetType, object parameter, string language);

	object ConvertBack(object value, Type targetType, object parameter, string language);
}

public class BindingBase : DependencyObject
{
	public BindingBase()
	{
	}
}

public class Binding : BindingBase
{
	public Binding()
	{
	}

	public PropertyPath Path { get; set; } = null!;

	public BindingMode Mode { get; set; } = BindingMode.OneWay;

	public object Source { get; set; } = null!;

	public string ElementName { get; set; } = null!;

	public IValueConverter Converter { get; set; } = null!;

	public object ConverterParameter { get; set; } = null!;

	public string ConverterLanguage { get; set; } = null!;

	public object FallbackValue { get; set; } = DependencyProperty.UnsetValue;

	public object TargetNullValue { get; set; } = DependencyProperty.UnsetValue;

	public UpdateSourceTrigger UpdateSourceTrigger { get; set; }
}

/// <summary>Phase-1 binding: OneTime and OneWay over a dotted CLR path.</summary>
public sealed class BindingOperations
{
	static readonly ConditionalWeakTable<DependencyObject, List<BindingExpression>> _expressions =
		new ConditionalWeakTable<DependencyObject, List<BindingExpression>>();

	BindingOperations()
	{
	}

	public static void SetBinding(DependencyObject target, DependencyProperty dp, BindingBase binding)
	{
		if (target == null) throw new ArgumentNullException(nameof(target));
		if (dp == null) throw new ArgumentNullException(nameof(dp));
		if (binding is not Binding b)
			throw new ArgumentException("Only a Binding is supported.", nameof(binding));
		if (b.Mode == BindingMode.TwoWay)
			throw new NotSupportedException("TwoWay bindings are not supported yet (planned for phase 4).");
		var list = _expressions.GetOrCreateValue(target);
		list.RemoveAll(e =>
		{
			if (e.Property != dp) return false;
			e.Dispose();
			return true;
		});
		var expression = new BindingExpression(target, dp, b);
		list.Add(expression);
		expression.Refresh();
	}

	/// <summary>Re-resolves every binding of <paramref name="target"/> (its DataContext or parent changed).</summary>
	internal static void Refresh(DependencyObject target)
	{
		if (!_expressions.TryGetValue(target, out var list))
			return;
		foreach (var expression in list.ToArray())
			expression.Refresh();
	}
}

sealed class BindingExpression : IDisposable
{
	readonly DependencyObject _target;
	readonly Binding _binding;
	readonly List<Action> _unsubscribe = new List<Action>();
	bool _disposed;
	bool _oneTimeDone;

	public BindingExpression(DependencyObject target, DependencyProperty property, Binding binding)
	{
		_target = target;
		Property = property;
		_binding = binding;
	}

	public DependencyProperty Property { get; }

	public void Dispose()
	{
		_disposed = true;
		Unsubscribe();
	}

	void Unsubscribe()
	{
		foreach (var undo in _unsubscribe)
			undo();
		_unsubscribe.Clear();
	}

	public void Refresh()
	{
		if (_disposed || (_binding.Mode == BindingMode.OneTime && _oneTimeDone))
			return;
		Unsubscribe();
		bool resolved = TryResolve(out object? value);
		if (resolved && _binding.Mode == BindingMode.OneTime)
			_oneTimeDone = true;
		Push(resolved, value);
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
		// A binding on DataContext itself resolves against the parent's DataContext.
		DependencyObject? start = _target;
		if (Property == FrameworkElement.DataContextProperty)
			start = (_target as FrameworkElement)?.ParentCore;
		return FrameworkElement.ResolveDataContext(start);
	}

	bool TryResolve(out object? value)
	{
		value = null;
		object? current = ResolveSource();
		string path = _binding.Path?.Path ?? string.Empty;
		if (path.Length == 0 || path == ".")
		{
			Watch(current, null);
			value = current;
			return current != null;
		}
		var segments = path.Split('.');
		for (int i = 0; i < segments.Length; i++)
		{
			if (current == null)
				return false;
			Watch(current, segments[i]);
			var property = current.GetType().GetProperty(segments[i], BindingFlags.Public | BindingFlags.Instance);
			if (property == null)
				return false;
			current = property.GetValue(current);
		}
		value = current;
		return true;
	}

	void Watch(object? source, string? propertyName)
	{
		if (source == null || _binding.Mode != BindingMode.OneWay)
			return;
		if (source is INotifyPropertyChanged notify)
		{
			PropertyChangedEventHandler handler = (s, e) =>
			{
				if (string.IsNullOrEmpty(e.PropertyName) || propertyName == null || e.PropertyName == propertyName)
					Refresh();
			};
			notify.PropertyChanged += handler;
			_unsubscribe.Add(() => notify.PropertyChanged -= handler);
		}
		else if (source is DependencyObject dobj && propertyName != null)
		{
			var dpProperty = source.GetType().GetProperty(
				propertyName + "Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
			if (dpProperty?.GetValue(null) is DependencyProperty dp)
			{
				long token = dobj.RegisterPropertyChangedCallback(dp, (o, p) => Refresh());
				_unsubscribe.Add(() => dobj.UnregisterPropertyChangedCallback(dp, token));
			}
		}
	}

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
				value = _binding.Converter.Convert(
					value!, Property.PropertyType, _binding.ConverterParameter, _binding.ConverterLanguage
					?? CultureInfo.CurrentUICulture.Name);
			if (value == null && _binding.TargetNullValue != DependencyProperty.UnsetValue)
				value = _binding.TargetNullValue;
			result = value;
		}
		try
		{
			if (result != null && !Property.PropertyType.IsInstanceOfType(result))
				result = Property.PropertyType == typeof(string)
					? Convert.ToString(result, CultureInfo.CurrentCulture)
					: XamlBindingHelper.ConvertValue(Property.PropertyType, result);
			_target.SetValue(Property, result!);
		}
		catch (Exception ex) when (ex is XamlParseException or ArgumentException or InvalidCastException
			or FormatException)
		{
			if (_binding.FallbackValue != DependencyProperty.UnsetValue)
				_target.SetValue(Property, _binding.FallbackValue);
		}
	}
}
