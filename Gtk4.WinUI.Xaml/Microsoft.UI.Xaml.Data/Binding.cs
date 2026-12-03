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

	public RelativeSource RelativeSource { get; set; } = null!;

	public UpdateSourceTrigger UpdateSourceTrigger { get; set; }
}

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
		var list = _expressions.GetOrCreateValue(target);
		list.RemoveAll(e =>
		{
			if (e.Property != dp) return false;
			e.Dispose();
			return true;
		});
		var expression = new BindingExpression(target, dp, b);
		list.Add(expression);
		expression.Start();
	}

	/// <summary>Binds a style setter: the expression writes the style layer, so a local value or binding wins.</summary>
	internal static void SetStyleBinding(DependencyObject target, DependencyProperty dp, Binding binding)
	{
		var list = _expressions.GetOrCreateValue(target);
		if (target.HasLocalValue(dp) || list.Exists(e => e.Property == dp && !e.StyleLayer))
			return;
		ClearStyleBinding(target, dp);
		var expression = new BindingExpression(target, dp, binding) { StyleLayer = true };
		list.Add(expression);
		expression.Start();
	}

	/// <summary>Releases the binding a style put on <paramref name="dp"/>; false when there was none.</summary>
	internal static bool ClearStyleBinding(DependencyObject target, DependencyProperty dp)
	{
		if (!_expressions.TryGetValue(target, out var list))
			return false;
		return list.RemoveAll(e =>
		{
			if (e.Property != dp || !e.StyleLayer) return false;
			e.Dispose();
			return true;
		}) > 0;
	}

	internal static BindingExpression? Get(DependencyObject target, DependencyProperty dp) =>
		_expressions.TryGetValue(target, out var list) ? list.Find(e => e.Property == dp) : null;

	/// <summary>Re-resolves every binding of <paramref name="target"/> (its DataContext or parent changed).</summary>
	internal static void Refresh(DependencyObject target)
	{
		if (!_expressions.TryGetValue(target, out var list))
			return;
		foreach (var expression in list.ToArray())
			expression.Refresh();
	}
}
