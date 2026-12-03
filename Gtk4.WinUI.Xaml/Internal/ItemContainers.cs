using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Turns the data of a menu-items collection into containers: a NavigationViewItemBase is its own container, any other
/// object gets a NavigationViewItem showing it (kept across rebuilds), through the item template when there is one.
/// A template whose root is a NavigationViewItemBase supplies the container itself, as in WinUI.
/// </summary>
sealed class ItemContainers
{
	readonly Dictionary<object, NavigationViewItemBase> _wrappers =
		new Dictionary<object, NavigationViewItemBase>(ReferenceEqualityComparer.Instance);
	DataTemplate? _template;
	DataTemplateSelector? _selector;

	public List<NavigationViewItemBase> Build(
		IEnumerable<object>? data, DataTemplate? template = null, DataTemplateSelector? selector = null)
	{
		if (!ReferenceEquals(template, _template) || !ReferenceEquals(selector, _selector))
		{
			_wrappers.Clear();
			_template = template;
			_selector = selector;
		}
		var result = new List<NavigationViewItemBase>();
		var used = new HashSet<object>(ReferenceEqualityComparer.Instance);
		foreach (var d in data ?? System.Linq.Enumerable.Empty<object>())
		{
			if (d == null)
				continue;
			if (d is NavigationViewItemBase container)
			{
				result.Add(container);
				continue;
			}
			if (!_wrappers.TryGetValue(d, out var wrapper))
				_wrappers[d] = wrapper = Wrap(d);
			used.Add(d);
			result.Add(wrapper);
		}
		foreach (var key in new List<object>(_wrappers.Keys))
			if (!used.Contains(key))
				_wrappers.Remove(key);
		return result;
	}

	NavigationViewItemBase Wrap(object d)
	{
		var chosen = _template ?? _selector?.SelectTemplate(d);
		if (chosen?.LoadContent() is NavigationViewItemBase fromTemplate)
		{
			fromTemplate.DataContext = d;
			fromTemplate.Wrapped = d;
			return fromTemplate;
		}
		var item = new NavigationViewItem { Content = d, ContentTemplate = chosen! };
		item.Wrapped = d;
		return item;
	}
}
