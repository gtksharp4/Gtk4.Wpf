using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The default style of the text, ComboBox and item controls: a Style with the Fluent ControlTemplate, found by control
/// type when an element resolves its style. It is the bottom layer: a style from the resources or set on the element
/// is applied above it, so a style without a Template keeps the Fluent template (as the default style does in WinUI).
/// The registration lives in <see cref="Register"/>; one line hooks it into the generic dictionary of the application.
/// </summary>
static class TextGenericStyles
{
	static readonly Dictionary<Type, Lazy<Style>> _styles = new Dictionary<Type, Lazy<Style>>();

	static TextGenericStyles()
	{
		Register(typeof(ComboBox), ComboBoxTemplates.CreateStyle);
		Register(typeof(ComboBoxItem), ComboBoxTemplates.CreateItemStyle);
		Register(typeof(ListViewItem), ItemTemplates.CreateListViewItemStyle);
		Register(typeof(GridViewItem), ItemTemplates.CreateGridViewItemStyle);
		Register(typeof(NumberBox), NumberBoxTemplates.CreateStyle);
	}

	public static void Register(Type type, Func<Style> factory) => _styles[type] = new Lazy<Style>(factory);


	/// <summary>The default style of <paramref name="element"/>: that of its own type, else of its nearest base type.</summary>
	public static Style? Find(FrameworkElement element)
	{
		if (element is not Control control || _styles.Count == 0)
			return null;
		var key = control.DefaultStyleKeyCore as Type ?? element.GetType();
		for (var type = key; type != null && type != typeof(Control); type = type.BaseType)
			if (_styles.TryGetValue(type, out var lazy))
				return lazy.Value;
		return null;
	}

	/// <summary>The default style's setters with those of <paramref name="above"/> over them.</summary>
	public static Dictionary<DependencyProperty, Setter> Layer(
		Style? generic, Dictionary<DependencyProperty, Setter>? above)
	{
		var result = generic?.Flatten() ?? new Dictionary<DependencyProperty, Setter>();
		if (above != null)
			foreach (var pair in above)
				result[pair.Key] = pair.Value;
		return result;
	}
}
