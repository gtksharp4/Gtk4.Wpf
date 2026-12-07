using System;
using System.Reflection;

namespace Gtk4.MarkupCompiler
{
	// Additive WinUI helpers; the WPF members of the resolver are untouched.
	sealed partial class DpSymbolResolver
	{
		/// <summary>The XAML root namespace the generator emits against (WinUI 3 or UWP).</summary>
		internal string Ui { get; set; } = "Microsoft.UI.Xaml";

		/// <summary>The type of the value parameter of the public static <c>Set{name}</c> of an attached property.</summary>
		internal Type GetAttachedSetterType(string ownerFullName, string name)
		{
			if (!_hasReferences) return null;
			try
			{
				Type t = FindType(ownerFullName);
				MethodInfo m = t?.GetMethod("Set" + name,
					BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
				ParameterInfo[] ps = m?.GetParameters();
				return ps != null && ps.Length == 2 ? ps[1].ParameterType : null;
			}
			catch { return null; }
		}
	}
}
