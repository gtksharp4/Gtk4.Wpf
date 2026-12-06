using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using Microsoft.UI.Xaml.Data;

namespace Microsoft.UI.Xaml.Markup;

sealed partial class XamlLoader
{
	/// <summary>A parsed <c>{Name positional, key=value}</c> markup extension.</summary>
	sealed class ExtensionText
	{
		public string Name = "";
		public List<string> Positional = new List<string>();
		public List<KeyValuePair<string, string>> Named = new List<KeyValuePair<string, string>>();
	}

	static bool IsExtension(string text) =>
		text.Length >= 2 && text[0] == '{' && text[text.Length - 1] == '}' && !text.StartsWith("{}", StringComparison.Ordinal);

	static ExtensionText ParseExtension(string text)
	{
		string inner = text.Substring(1, text.Length - 2).Trim();
		int space = 0;
		while (space < inner.Length && !char.IsWhiteSpace(inner[space]))
			space++;
		var ext = new ExtensionText { Name = inner.Substring(0, space) };
		foreach (string part in SplitTop(inner.Substring(space)))
		{
			string p = part.Trim();
			if (p.Length == 0)
				continue;
			int eq = TopLevelEquals(p);
			if (eq < 0)
				ext.Positional.Add(Unquote(p));
			else
				ext.Named.Add(new KeyValuePair<string, string>(p.Substring(0, eq).Trim(), Unquote(p.Substring(eq + 1).Trim())));
		}
		return ext;
	}

	static string Unquote(string s) =>
		s.Length >= 2 && s[0] == '\'' && s[s.Length - 1] == '\'' ? s.Substring(1, s.Length - 2) : s;

	static int TopLevelEquals(string s)
	{
		int depth = 0;
		bool quoted = false;
		for (int i = 0; i < s.Length; i++)
		{
			char c = s[i];
			if (c == '\'') quoted = !quoted;
			else if (quoted) continue;
			else if (c == '{') depth++;
			else if (c == '}') depth--;
			else if (c == '=' && depth == 0) return i;
		}
		return -1;
	}

	static List<string> SplitTop(string s)
	{
		var parts = new List<string>();
		var sb = new StringBuilder();
		int depth = 0;
		bool quoted = false;
		foreach (char c in s)
		{
			if (c == '\'') quoted = !quoted;
			else if (!quoted && c == '{') depth++;
			else if (!quoted && c == '}') depth--;
			if (c == ',' && depth == 0 && !quoted)
			{
				parts.Add(sb.ToString());
				sb.Clear();
			}
			else
				sb.Append(c);
		}
		parts.Add(sb.ToString());
		return parts;
	}

	/// <summary>The extension name without its prefix; an <c>x:</c> prefix must really be the XAML namespace.</summary>
	static string ExtensionName(ExtensionText ext, XElement ctx)
	{
		int colon = ext.Name.IndexOf(':');
		if (colon < 0)
			return ext.Name;
		var ns = ctx.GetNamespaceOfPrefix(ext.Name.Substring(0, colon));
		if (IsCustomExtensionName(ext.Name, ctx))
			return ext.Name;
		if (ns == null || ns.NamespaceName != XamlTypeCatalog.XamlNs)
			throw Fail(ctx, "The markup extension '" + ext.Name + "' is not supported.");
		return "x:" + ext.Name.Substring(colon + 1);
	}

	object? Evaluate(ExtensionText ext, string name, Type type, XElement ctx)
	{
		switch (name)
		{
			case "StaticResource":
			case "ThemeResource":
				string? key = ext.Positional.Count > 0 ? ext.Positional[0]
					: ext.Named.Where(n => n.Key == "ResourceKey").Select(n => n.Value).FirstOrDefault();
				if (key == null)
					throw Fail(ctx, "{" + name + "} needs a resource key.");
				return Coerce(Resolve(key, _scopes, ctx), type, ctx);
			case "CustomResource":
				string? resourceKey = ext.Positional.Count > 0 ? ext.Positional[0]
					: ext.Named.Where(n => n.Key == "ResourceKey").Select(n => n.Value).FirstOrDefault();
				if (resourceKey == null)
					throw Fail(ctx, "{CustomResource} needs a resource key.");
				return Resources.CustomXamlResourceLoader.Resolve(
					resourceKey, _extensionTarget?.Target.GetType().FullName ?? string.Empty,
					_extensionTarget?.Member.Name ?? string.Empty, type);
			case "x:Null":
				return null;
			case "RelativeSource":
				string? mode = ext.Positional.Count > 0 ? ext.Positional[0]
					: ext.Named.Where(n => n.Key == "Mode").Select(n => n.Value).FirstOrDefault();
				if (mode != "Self" && mode != "TemplatedParent")
					throw Fail(ctx, "{RelativeSource " + mode + "} is not supported: WinUI only has Self and TemplatedParent.");
				return new RelativeSource { Mode = (RelativeSourceMode)Enum.Parse(typeof(RelativeSourceMode), mode) };
			case "TemplateBinding":
				return BuildBinding(ext, true, ctx);
			case "Binding":
				return BuildBinding(ext, false, ctx);
			case "x:Bind":
				throw Fail(ctx, "{x:Bind} is not supported by XamlReader.Load.");
		}
		if (IsCustomExtensionName(ext.Name, ctx))
			return EvaluateCustomExtension(ext, type, ctx);
		throw Fail(ctx, "The markup extension '" + ext.Name + "' is not supported.");
	}

	Binding BuildBinding(ExtensionText ext, bool templated, XElement ctx)
	{
		var binding = new Binding();
		string? path = ext.Positional.Count > 0 ? ext.Positional[0] : null;
		foreach (var n in ext.Named)
		{
			if (n.Key == "Path")
			{
				path = n.Value;
				continue;
			}
			if (templated)
				throw Fail(ctx, "{TemplateBinding} takes only a property name.");
			var property = typeof(Binding).GetProperty(n.Key);
			if (property == null || !property.CanWrite)
				throw Fail(ctx, "The binding property '" + n.Key + "' is not supported.");
			string trimmed = n.Value.Trim();
			object? value = IsExtension(trimmed)
				? Evaluate(ParseExtension(trimmed), ExtensionName(ParseExtension(trimmed), ctx), property.PropertyType, ctx)
				: ConvertText(n.Value, property.PropertyType, ctx);
			property.SetValue(binding, value);
		}
		if (templated && path == null)
			throw Fail(ctx, "{TemplateBinding} needs a property name.");
		if (path != null)
			binding.Path = new PropertyPath(path);
		if (templated)
		{
			binding.Mode = BindingMode.OneWay;
			binding.RelativeSource = new RelativeSource { Mode = RelativeSourceMode.TemplatedParent };
		}
		return binding;
	}

	/// <summary>Looks <paramref name="key"/> up in the resource scopes (innermost first), then the application.</summary>
	static object Resolve(string key, List<object> scopes, XElement ctx)
	{
		for (int i = scopes.Count - 1; i >= 0; i--)
		{
			var dictionary = scopes[i] as ResourceDictionary ?? (scopes[i] as FrameworkElement)?.ResourcesIfCreated;
			if (dictionary != null && dictionary.TryGetValue(key, out var found))
				return found;
		}
		var app = Application.Current;
		if (app != null && app.Resources.TryGetValue(key, out var fromApp))
			return fromApp;
		if (FluentResources.TryGet(key, ThemeResources.LookupTheme, out var fluent))
			return fluent;
		string message = "Cannot find a Resource with the Name/Key " + key;
		DebugSettings.Instance.RaiseResourceReferenceFailed(message);
		throw Fail(ctx, message);
	}

	// ---- value conversion ----

	object? ConvertText(string text, Type type, XElement ctx)
	{
		if (text.StartsWith("{}", StringComparison.Ordinal))
			text = text.Substring(2);
		if (type == typeof(string) || type == typeof(object))
			return text;
		if (type == typeof(Type))
			return ResolveTypeName(text, ctx);
		if (type == typeof(PropertyPath))
			return new PropertyPath(text.Trim());
		try
		{
			return XamlBindingHelper.ConvertValue(type, text);
		}
		catch (XamlParseException e)
		{
			throw Fail(ctx, e.Message, e);
		}
	}

	/// <summary>A value as <paramref name="type"/>: itself when it fits, else converted (a Color for a Brush).</summary>
	object? Coerce(object? value, Type type, XElement ctx)
	{
		if (value == null)
		{
			if (type.IsValueType && Nullable.GetUnderlyingType(type) == null)
				throw Fail(ctx, "A null value cannot be assigned to " + type.Name + ".");
			return null;
		}
		if (type.IsInstanceOfType(value))
			return value;
		try
		{
			return XamlBindingHelper.ConvertValue(type, value);
		}
		catch (XamlParseException e)
		{
			throw Fail(ctx, e.Message, e);
		}
	}
}
