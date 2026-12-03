using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Turns the data of a menu-items collection into containers: a NavigationViewItemBase is its own container, any other
/// object gets a NavigationViewItem showing it (kept across rebuilds). Item templates are not supported, so such an
/// object is shown through its ToString.
/// </summary>
sealed class ItemContainers
{
	readonly Dictionary<object, NavigationViewItemBase> _wrappers =
		new Dictionary<object, NavigationViewItemBase>(ReferenceEqualityComparer.Instance);

	public List<NavigationViewItemBase> Build(IEnumerable<object>? data)
	{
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
			{
				var item = new NavigationViewItem { Content = d };
				item.Wrapped = d;
				_wrappers[d] = wrapper = item;
			}
			used.Add(d);
			result.Add(wrapper);
		}
		foreach (var key in new List<object>(_wrappers.Keys))
			if (!used.Contains(key))
				_wrappers.Remove(key);
		return result;
	}
}
