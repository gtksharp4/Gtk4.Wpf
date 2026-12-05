using System;
using System.Linq;

namespace Gtk4.MarkupCompiler
{
	// A type with no content property that is itself a list (SwipeItems) takes its XAML children as items.
	sealed partial class DpSymbolResolver
	{
		/// <summary>The item type of <paramref name="typeFullName"/> when it implements <c>IList&lt;T&gt;</c>, else null.</summary>
		internal Type ImplicitListItemType(string typeFullName)
		{
			if (!_hasReferences) return null;
			try
			{
				Type t = FindType(typeFullName);
				return t?.GetInterfaces()
					.FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition().FullName == "System.Collections.Generic.IList`1")
					?.GetGenericArguments()[0];
			}
			catch { return null; }
		}
	}
}
