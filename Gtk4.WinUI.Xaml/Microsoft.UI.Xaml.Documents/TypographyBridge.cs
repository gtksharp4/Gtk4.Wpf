using System;
using System.Collections.Generic;
using System.Reflection;
using Wpf = System.Windows;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// Hands the <see cref="Typography"/> values set on a text control or text element to its WPF peer, which draws
/// them as Pango <c>font_features</c>. Every property of <see cref="Typography"/> has a WPF property of the same name
/// (the enums match by member name; their numeric values differ).
/// </summary>
static class TypographyBridge
{
	static readonly Dictionary<DependencyProperty, Wpf.DependencyProperty> Map = Build();

	static Dictionary<DependencyProperty, Wpf.DependencyProperty> Build()
	{
		var map = new Dictionary<DependencyProperty, Wpf.DependencyProperty>();
		const BindingFlags Flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
		foreach (var property in typeof(Typography).GetProperties(Flags))
		{
			if (property.PropertyType != typeof(DependencyProperty) || !property.Name.EndsWith("Property", StringComparison.Ordinal))
				continue;
			var target = typeof(WpfD.Typography).GetField(property.Name, Flags)?.GetValue(null) as Wpf.DependencyProperty;
			if (target != null)
				map[(DependencyProperty)property.GetValue(null)!] = target;
		}
		return map;
	}

	internal static bool IsTypography(DependencyProperty dp) => Map.ContainsKey(dp);

	/// <summary>Copies the locally set Typography values of <paramref name="source"/> to <paramref name="target"/>.</summary>
	internal static void Apply(DependencyObject source, Wpf.DependencyObject target)
	{
		foreach (var pair in Map)
		{
			var wpf = pair.Value;
			if (source.HasLocalValue(pair.Key))
				target.SetValue(wpf, Convert(source.GetValue(pair.Key), wpf.PropertyType));
			else if (target.ReadLocalValue(wpf) != Wpf.DependencyProperty.UnsetValue)
				target.ClearValue(wpf);
		}
	}

	static object Convert(object value, Type wpfType) =>
		value is Enum ? Enum.Parse(wpfType, value.ToString()!) : value;
}
