using System;
using System.Collections.Generic;
using System.Reflection;

namespace Gtk4.MarkupCompiler
{
	// Additive helpers for compiled bindings and x:Uid.
	sealed partial class DpSymbolResolver
	{
		/// <summary>The delegate type of the public event <paramref name="name"/> (declared on the type or a base).</summary>
		internal Type FindEventHandlerType(string typeFullName, string name)
		{
			if (!_hasReferences) return null;
			try
			{
				for (Type t = FindType(typeFullName); t != null; t = SafeBase(t))
				{
					EventInfo ev = t.GetEvent(name,
						BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
					if (ev != null) return ev.EventHandlerType;
				}
			}
			catch { }
			return null;
		}

		/// <summary>The public settable properties of the type (and its bases) with their types.</summary>
		internal List<KeyValuePair<string, Type>> SettableProperties(string typeFullName)
		{
			var result = new List<KeyValuePair<string, Type>>();
			if (!_hasReferences) return result;
			try
			{
				var seen = new HashSet<string>(StringComparer.Ordinal);
				for (Type t = FindType(typeFullName); t != null; t = SafeBase(t))
					foreach (PropertyInfo p in t.GetProperties(
						BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
						if (p.GetSetMethod() != null && p.GetIndexParameters().Length == 0 && seen.Add(p.Name))
							result.Add(new KeyValuePair<string, Type>(p.Name, p.PropertyType));
			}
			catch { }
			return result;
		}
	}
}
