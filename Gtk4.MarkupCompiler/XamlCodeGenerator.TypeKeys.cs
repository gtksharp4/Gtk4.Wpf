using System;

namespace Gtk4.MarkupCompiler
{
	public partial class XamlCodeGenerator
	{
		/// <summary>
		/// The key of a Style: its <c>x:Key</c>, or its TargetType for a key-less Style
		/// (WPF's <c>DictionaryKeyProperty</c> of Style).
		/// </summary>
		string StyleResourceKey(string key, string targetTypeAttr)
		{
			if (key != null) return ResourceKeyExpression(EscapeString(key));
			return targetTypeAttr != null && ResolveTypeRefName(targetTypeAttr) is string t ? $"typeof({t})" : null;
		}

		/// <summary>A resource key as C#: <c>typeof(T)</c> for <c>{x:Type T}</c>, else a string literal.</summary>
		string ResourceKeyExpression(string escapedKey)
		{
			if (escapedKey.StartsWith("{x:Type", StringComparison.Ordinal) && ResolveTypeRefName(escapedKey) is string t)
				return $"typeof({t})";
			// A nested {x:Static ...} is the key object itself (e.g. a ResourceKey), not its text.
			if (IsXStatic(escapedKey, out string staticExpr, _prefixMap, ProbePresentationType)) return staticExpr;
			return "\"" + escapedKey + "\"";
		}

		// A type name nested in a markup extension: [prefix:]Type, optionally wrapped in {x:Type}.
		string NestedTypeName(string value)
		{
			if (!TryParseTypeRef(value, out string prefix, out string local)) return value;
			if (prefix.Length > 0 && _prefixMap.TryGetValue(prefix, out string clrNs) && clrNs.Length > 0)
				return "global::" + clrNs + "." + local;
			return WpfXmlnsMap.Resolve(local) ?? ProbePresentationType(local) ?? local;
		}
	}
}
