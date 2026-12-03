using System;

namespace Gtk4.MarkupCompiler
{
	// Enum lookup for object elements such as <ElementTheme>Light</ElementTheme>.
	sealed partial class DpSymbolResolver
	{
		/// <summary>The enum type named <paramref name="typeFullName"/>, or null when it is not an enum.</summary>
		internal Type FindEnumType(string typeFullName)
		{
			if (!_hasReferences) return null;
			try
			{
				Type t = FindType(typeFullName);
				return t != null && t.IsEnum ? t : null;
			}
			catch { return null; }
		}

		/// <summary>The struct (not enum) named <paramref name="typeFullName"/>, or null when it is not one.</summary>
		internal Type FindValueType(string typeFullName)
		{
			if (!_hasReferences) return null;
			try
			{
				Type t = FindType(typeFullName);
				return t != null && t.IsValueType && !t.IsEnum ? t : null;
			}
			catch { return null; }
		}
	}
}
