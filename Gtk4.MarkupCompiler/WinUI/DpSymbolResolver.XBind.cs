using System;
using System.Reflection;

namespace Gtk4.MarkupCompiler
{
	// Additive helpers for compiled bindings.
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
	}
}
