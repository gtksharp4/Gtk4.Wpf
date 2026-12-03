using System;
using System.Reflection;

namespace Gtk4.MarkupCompiler
{
	// Additive styling helpers; the WPF members of the resolver are untouched.
	sealed partial class DpSymbolResolver
	{
		/// <summary>The return type of the public static <c>Get{name}</c> of an attached collection property.</summary>
		internal Type GetAttachedGetterType(string ownerFullName, string name)
		{
			if (!_hasReferences) return null;
			try
			{
				Type t = FindType(ownerFullName);
				MethodInfo m = t?.GetMethod("Get" + name,
					BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
				ParameterInfo[] ps = m?.GetParameters();
				return ps != null && ps.Length == 1 ? m.ReturnType : null;
			}
			catch { return null; }
		}
	}
}
