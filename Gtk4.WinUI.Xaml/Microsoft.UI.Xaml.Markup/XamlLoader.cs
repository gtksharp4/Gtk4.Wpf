using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Documents;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>The run-time XAML interpreter behind <see cref="XamlReader"/>.</summary>
sealed partial class XamlLoader
{
	const string McNs = "http://schemas.openxmlformats.org/markup-compatibility/2006";
	const string XmlNs = "http://www.w3.org/XML/1998/namespace";

	static readonly Regex _conditional = new Regex(
		@"^(?<ns>[^?]+)\?(?<name>Is[A-Za-z]+)\((?<args>[^)]*)\)\s*$", RegexOptions.Compiled);

	readonly HashSet<string> _ignored;
	readonly bool _validateTemplates;
	readonly List<object> _scopes;
	readonly Stack<Type> _styleTargets = new Stack<Type>();
	readonly HashSet<string> _names = new HashSet<string>(StringComparer.Ordinal);

	XamlLoader(HashSet<string> ignored, bool validateTemplates, List<object> scopes)
	{
		_ignored = ignored;
		_validateTemplates = validateTemplates;
		_scopes = scopes;
	}

	public static object Load(string xaml, bool validateTemplates)
	{
		XElement root;
		try
		{
			root = XDocument.Parse(xaml, LoadOptions.SetLineInfo).Root!;
		}
		catch (XmlException e)
		{
			throw new XamlParseException("XAML parsing failed: " + e.Message, e);
		}
		var ignored = new HashSet<string>(StringComparer.Ordinal) { McNs, XmlNs };
		ApplyConditionalXaml(root);
		foreach (var e in root.DescendantsAndSelf())
			foreach (var a in e.Attributes().Where(a => a.Name.NamespaceName == McNs && a.Name.LocalName == "Ignorable"))
				foreach (string prefix in a.Value.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
				{
					var ns = e.GetNamespaceOfPrefix(prefix);
					if (ns != null)
						ignored.Add(ns.NamespaceName);
				}
		var loader = new XamlLoader(ignored, validateTemplates, new List<object>());
		try
		{
			return loader.CreateObject(root);
		}
		catch (XamlParseException)
		{
			throw;
		}
		catch (Exception e) when (e is not OutOfMemoryException)
		{
			throw Fail(root, Unwrap(e).Message, e);
		}
	}

	internal static Exception Unwrap(Exception e) => e is TargetInvocationException { InnerException: { } i } ? Unwrap(i) : e;

	internal static XamlParseException Fail(XObject at, string message, Exception? inner = null)
	{
		string where = at is IXmlLineInfo li && li.HasLineInfo()
			? " [Line: " + li.LineNumber.ToString(CultureInfo.InvariantCulture) + " Position: "
				+ li.LinePosition.ToString(CultureInfo.InvariantCulture) + "]" : "";
		return inner == null ? new XamlParseException(message + where) : new XamlParseException(message + where, inner);
	}

	// ---- conditional XAML (presentation?IsApiContractPresent(...)) ----

	const int UniversalContractVersion = 19;

	static void ApplyConditionalXaml(XElement root)
	{
		var conditionals = new Dictionary<string, KeyValuePair<bool, string>>(StringComparer.Ordinal);
		foreach (var e in root.DescendantsAndSelf())
			foreach (var a in e.Attributes().Where(a => a.IsNamespaceDeclaration && a.Value.IndexOf('?') >= 0))
			{
				var m = _conditional.Match(a.Value);
				if (!m.Success)
					throw Fail(e, "Conditional XAML (" + a.Value + ") is not supported.");
				conditionals[a.Value] = new KeyValuePair<bool, string>(
					Evaluate(m.Groups["name"].Value, m.Groups["args"].Value, a.Value, e), m.Groups["ns"].Value);
			}
		if (conditionals.Count == 0)
			return;
		foreach (var e in root.DescendantsAndSelf().ToList())
			if (e.Parent != null && conditionals.TryGetValue(e.Name.NamespaceName, out var cond) && !cond.Key)
				e.Remove();
		foreach (var e in root.DescendantsAndSelf().Where(x => x == root || x.Parent != null).ToList())
		{
			foreach (var a in e.Attributes().ToList())
			{
				if (a.IsNamespaceDeclaration)
				{
					if (a.Value.IndexOf('?') >= 0)
						a.Remove();
					continue;
				}
				if (!conditionals.TryGetValue(a.Name.NamespaceName, out var cond))
					continue;
				a.Remove();
				if (cond.Key)
					e.SetAttributeValue(XName.Get(a.Name.LocalName), a.Value);
			}
			if (conditionals.TryGetValue(e.Name.NamespaceName, out var own))
				e.Name = XName.Get(e.Name.LocalName, own.Value);
		}
	}

	static bool Evaluate(string predicate, string args, string declaration, XElement at)
	{
		string[] a = args.Split(',').Select(s => s.Trim()).ToArray();
		switch (predicate)
		{
			case "IsApiContractPresent": return ContractPresent(a, declaration, at);
			case "IsApiContractNotPresent": return !ContractPresent(a, declaration, at);
			case "IsTypePresent": return XamlTypeCatalog.FindByFullName(a[0], false) != null;
			case "IsTypeNotPresent": return XamlTypeCatalog.FindByFullName(a[0], false) == null;
			case "IsPropertyPresent": return PropertyPresent(a);
			case "IsPropertyNotPresent": return !PropertyPresent(a);
		}
		throw Fail(at, "Conditional XAML (" + declaration + ") is not supported.");
	}

	static bool PropertyPresent(string[] a)
	{
		var type = a.Length == 2 ? XamlTypeCatalog.FindByFullName(a[0], false) : null;
		return type != null && XamlTypeCatalog.FindProperty(type, a[1]) != null;
	}

	static bool ContractPresent(string[] args, string declaration, XElement at)
	{
		if (args.Length < 2 || !int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int major))
			throw Fail(at, "Conditional XAML (" + declaration + ") is not supported.");
		return args[0] == "Windows.Foundation.UniversalApiContract" && major <= UniversalContractVersion;
	}

	// ---- objects ----

	bool IsIgnored(XName name) => _ignored.Contains(name.NamespaceName);

	static bool IsPropertyElement(XElement e) => e.Name.LocalName.IndexOf('.') > 0 && e.Name.NamespaceName != XamlTypeCatalog.XamlNs;

	Type ResolveType(XElement e)
	{
		string ns = e.Name.NamespaceName;
		var type = XamlTypeCatalog.Find(ns, e.Name.LocalName);
		if (type == null)
			throw Fail(e, "The type '" + e.Name.LocalName + "' was not found in the XML namespace '" + ns
				+ "'. Check the xmlns declaration and the type name.");
		return type;
	}

	/// <summary>A type name as an attribute spells it: <c>Button</c> or <c>local:Item</c>.</summary>
	Type ResolveTypeName(string text, XElement ctx)
	{
		text = text.Trim();
		int colon = text.IndexOf(':');
		XNamespace? ns;
		string local;
		if (colon < 0)
		{
			ns = ctx.GetDefaultNamespace();
			local = text;
		}
		else
		{
			ns = ctx.GetNamespaceOfPrefix(text.Substring(0, colon));
			local = text.Substring(colon + 1);
			if (ns == null)
				throw Fail(ctx, "The prefix of '" + text + "' is not declared.");
		}
		return XamlTypeCatalog.Find(ns.NamespaceName, local)
			?? throw Fail(ctx, "The type '" + text + "' was not found.");
	}

	object CreateObject(XElement e)
	{
		if (e.Name.NamespaceName == XamlTypeCatalog.XamlNs)
			return CreateXamlLiteral(e);
		var type = ResolveType(e);
		if (typeof(FrameworkTemplate).IsAssignableFrom(type))
			return CreateTemplate(e, type);
		string? text = ValueText(e, type);
		if (text != null)
			return ConvertText(text, type, e)!;
		object obj;
		if (type.IsValueType)
			obj = Activator.CreateInstance(type)!;
		else
		{
			if (type.IsAbstract || type.GetConstructor(Type.EmptyTypes) == null)
				throw Fail(e, "The type '" + type.FullName + "' cannot be created in XAML: it has no public parameterless constructor.");
			try { obj = Activator.CreateInstance(type)!; }
			catch (TargetInvocationException ex) { throw Fail(e, Unwrap(ex).Message, ex); }
		}
		bool scope = obj is FrameworkElement or ResourceDictionary;
		if (scope)
			_scopes.Add(obj);
		try
		{
			ProcessAttributes(obj, type, e);
			var style = obj as Style;
			if (style?.TargetType != null)
				_styleTargets.Push(style.TargetType);
			try { ProcessChildren(obj, type, e); }
			finally
			{
				if (style?.TargetType != null)
					_styleTargets.Pop();
			}
		}
		finally
		{
			if (scope)
				_scopes.RemoveAt(_scopes.Count - 1);
		}
		return obj;
	}

	/// <summary>The text of an element that is only a value (<c>&lt;Color&gt;#F00&lt;/Color&gt;</c>), else null.</summary>
	static string? ValueText(XElement e, Type type)
	{
		bool valueLike = type.IsEnum || type.IsValueType || type == typeof(string) || type == typeof(Uri);
		if (!valueLike || e.Elements().Any() || e.Attributes().Any(a => !a.IsNamespaceDeclaration && !IsKeyOrName(a)))
			return null;
		string text = e.Value.Trim();
		return text.Length == 0 && type.IsValueType && !type.IsEnum ? null : text;
	}

	static bool IsKeyOrName(XAttribute a) =>
		a.Name.NamespaceName == XamlTypeCatalog.XamlNs && (a.Name.LocalName == "Key" || a.Name.LocalName == "Name");

	object CreateXamlLiteral(XElement e)
	{
		string text = e.Value.Trim();
		try
		{
			switch (e.Name.LocalName)
			{
				case "String": return text;
				case "Boolean": return bool.Parse(text);
				case "Double": return text is "NaN" ? double.NaN : double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
				case "Single": return float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
				case "Int32": return int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
				case "Int64": return long.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
				case "Byte": return byte.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
				case "Char": return text.Length == 1 ? text[0] : throw new FormatException("A Char needs one character.");
				case "Object": return new object();
			}
		}
		catch (Exception ex) when (ex is FormatException or OverflowException)
		{
			throw Fail(e, "Cannot convert '" + text + "' to " + e.Name.LocalName + ".", ex);
		}
		throw Fail(e, "The XAML language element 'x:" + e.Name.LocalName + "' is not supported.");
	}

	// ---- templates ----

	object CreateTemplate(XElement e, Type type)
	{
		var template = (FrameworkTemplate)Activator.CreateInstance(type)!;
		foreach (var a in e.Attributes())
		{
			if (a.IsNamespaceDeclaration || IsIgnored(a.Name) || a.Name.NamespaceName == XamlTypeCatalog.XamlNs)
				continue;
			if (a.Name.LocalName == "TargetType" && template is ControlTemplate ct)
				ct.TargetType = ResolveTypeName(a.Value, e);
			else if (a.Name.LocalName == "DataType")
				continue;
			else
				throw Fail(e, "The attribute '" + a.Name.LocalName + "' is not supported on a " + type.Name + ".");
		}
		var roots = e.Elements().Where(c => !IsIgnored(c.Name)).ToList();
		if (roots.Count != 1 || IsPropertyElement(roots[0]))
			throw Fail(e, "A " + type.Name + " must contain exactly one root element.");
		var root = roots[0];
		var snapshot = _scopes.ToList();
		var ignored = _ignored;
		bool validate = _validateTemplates;
		template.TreeFactory = _ =>
		{
			var loader = new XamlLoader(ignored, validate, snapshot.ToList());
			try
			{
				return loader.CreateObject(root) as FrameworkElement
					?? throw Fail(root, "The root of a " + type.Name + " must be a FrameworkElement.");
			}
			catch (XamlParseException)
			{
				throw;
			}
			catch (Exception ex) when (ex is not OutOfMemoryException)
			{
				throw Fail(root, Unwrap(ex).Message, ex);
			}
		};
		if (_validateTemplates)
			template.TreeFactory(null);
		return template;
	}
}
