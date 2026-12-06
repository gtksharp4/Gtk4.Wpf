using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>
/// Finds the CLR types behind XAML names and answers the structural questions the runtime loader and the metadata
/// provider share (content property, collection and dictionary shape). The default XAML namespace covers the same CLR
/// namespaces as the build-time WinUI front end; <c>using:</c> and <c>clr-namespace:</c> namespaces are searched in
/// every loaded assembly; a custom XML namespace is mapped by the application's <see cref="IXamlMetadataProvider"/>.
/// </summary>
static class XamlTypeCatalog
{
	public const string PresentationNs = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
	public const string XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";

	const string Ui = "Microsoft.UI.Xaml";

	static readonly string[] _presentationNamespaces =
	{
		Ui, Ui + ".Controls", Ui + ".Controls.Primitives", Ui + ".Media", Ui + ".Media.Imaging",
		Ui + ".Media.Animation", Ui + ".Media.Media3D", Ui + ".Shapes", Ui + ".Documents", Ui + ".Data", Ui + ".Input",
		Ui + ".Navigation", Ui + ".Automation", "Windows.UI",
	};

	static readonly ConcurrentDictionary<string, Type?> _byFullName = new ConcurrentDictionary<string, Type?>();

	static readonly Assembly[] _layerAssemblies =
	{
		typeof(XamlTypeCatalog).Assembly, typeof(DependencyObject).Assembly,
	};

	/// <summary>The provider consulted for types and XML namespaces the layer does not know: the application's own.</summary>
	internal static Func<IXamlMetadataProvider?> ProviderSource { get; set; } = () => Application.Current as IXamlMetadataProvider;

	/// <summary>The type <paramref name="localName"/> of the XML namespace <paramref name="xmlNamespace"/>, or null.</summary>
	public static Type? Find(string xmlNamespace, string localName)
	{
		foreach (string ns in ClrNamespaces(xmlNamespace, out bool layerOnly))
		{
			var type = FindByFullName(ns + "." + localName, layerOnly);
			if (type != null)
				return type;
		}
		var provider = ProviderSource();
		if (provider == null)
			return null;
		foreach (var definition in provider.GetXmlnsDefinitions() ?? Array.Empty<XmlnsDefinition>())
			if (definition.XmlNamespace == xmlNamespace)
			{
				var type = FindByFullName(definition.Namespace + "." + localName, false);
				if (type != null)
					return type;
			}
		return provider.GetXamlType(xmlNamespace + "." + localName)?.UnderlyingType;
	}

	static IEnumerable<string> ClrNamespaces(string xmlNamespace, out bool layerOnly)
	{
		layerOnly = false;
		if (xmlNamespace == PresentationNs)
		{
			layerOnly = true;
			return _presentationNamespaces;
		}
		if (xmlNamespace.StartsWith("using:", StringComparison.Ordinal))
			return new[] { xmlNamespace.Substring(6).Trim() };
		if (xmlNamespace.StartsWith("clr-namespace:", StringComparison.Ordinal))
		{
			string ns = xmlNamespace.Substring(14);
			int semicolon = ns.IndexOf(';');
			return new[] { (semicolon < 0 ? ns : ns.Substring(0, semicolon)).Trim() };
		}
		return Array.Empty<string>();
	}

	/// <summary>A public type of the layer or, unless <paramref name="layerOnly"/>, of any loaded assembly.</summary>
	public static Type? FindByFullName(string fullName, bool layerOnly)
	{
		string key = (layerOnly ? "L:" : "A:") + fullName;
		if (_byFullName.TryGetValue(key, out var cached))
			return cached;
		Type? found = null;
		foreach (var assembly in layerOnly ? _layerAssemblies : AppDomain.CurrentDomain.GetAssemblies())
		{
			if (assembly.IsDynamic)
				continue;
			try { found = assembly.GetType(fullName, false); }
			catch (Exception e) when (e is FileNotFoundException or FileLoadException or BadImageFormatException) { }
			if (found != null && (found.IsPublic || found.IsNestedPublic))
				break;
			found = null;
		}
		// Only found types are cached: an assembly may be loaded later.
		if (found != null)
			_byFullName[key] = found;
		return found;
	}

	/// <summary>The content property of <paramref name="type"/> (declared on it or the nearest base), or null.</summary>
	public static PropertyInfo? ContentProperty(Type type)
	{
		for (var t = type; t != null; t = t.BaseType)
		{
			string? name = ContentPropertyName(t);
			if (name == null)
				continue;
			return FindProperty(type, name);
		}
		return null;
	}

	static string? ContentPropertyName(Type type)
	{
		foreach (var data in type.GetCustomAttributesData())
		{
			if (data.AttributeType.Name != nameof(ContentPropertyAttribute))
				continue;
			foreach (var named in data.NamedArguments)
				if (named.MemberName == nameof(ContentPropertyAttribute.Name) && named.TypedValue.Value is string s)
					return s;
			if (data.ConstructorArguments.Count > 0 && data.ConstructorArguments[0].Value is string c)
				return c;
		}
		return null;
	}

	public static PropertyInfo? FindProperty(Type type, string name)
	{
		for (var t = type; t != null; t = t.BaseType)
		{
			var property = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly,
				null, null, Type.EmptyTypes, null);
			if (property != null)
				return property;
		}
		return null;
	}

	/// <summary>The dependency property <c>NameProperty</c> declared by or inherited into <paramref name="owner"/>.</summary>
	public static DependencyProperty? FindDependencyProperty(Type owner, string name) =>
		owner.GetProperty(name + "Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
			?.GetValue(null) as DependencyProperty;

	public static bool IsDictionary(Type type) =>
		type != typeof(string) && (typeof(IDictionary).IsAssignableFrom(type) || DictionaryInterface(type) != null);

	public static Type? DictionaryInterface(Type type) =>
		type.GetInterfaces().Concat(new[] { type })
			.FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDictionary<,>));

	/// <summary>True for a type XAML fills by calling <c>Add</c> (not a string, not an object, not a dictionary).</summary>
	public static bool IsCollection(Type type)
	{
		if (type == typeof(string) || type == typeof(object) || type.IsValueType || IsDictionary(type))
			return false;
		return CollectionInterface(type) != null || typeof(IList).IsAssignableFrom(type)
			|| type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
				.Any(m => m.Name == "Add" && m.GetParameters().Length == 1);
	}

	static Type? CollectionInterface(Type type) =>
		type.GetInterfaces().Concat(new[] { type })
			.FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICollection<>));

	public static Type ItemType(Type collection)
	{
		var generic = CollectionInterface(collection);
		if (generic != null)
			return generic.GetGenericArguments()[0];
		var add = collection.GetMethods(BindingFlags.Public | BindingFlags.Instance)
			.FirstOrDefault(m => m.Name == "Add" && m.GetParameters().Length == 1);
		return add?.GetParameters()[0].ParameterType ?? typeof(object);
	}

	public static void AddItem(object collection, object? item)
	{
		var generic = CollectionInterface(collection.GetType());
		if (generic != null)
		{
			generic.GetMethod("Add")!.Invoke(collection, new[] { item });
			return;
		}
		if (collection is IList list)
		{
			list.Add(item);
			return;
		}
		collection.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
			.First(m => m.Name == "Add" && m.GetParameters().Length == 1).Invoke(collection, new[] { item });
	}

	public static void AddEntry(object dictionary, object key, object? value)
	{
		var generic = DictionaryInterface(dictionary.GetType());
		if (generic != null)
		{
			var args = generic.GetGenericArguments();
			generic.GetMethod("Add")!.Invoke(dictionary,
				new[] { Coerce(key, args[0]), value });
			return;
		}
		((IDictionary)dictionary).Add(key, value);
	}

	static object Coerce(object key, Type type) => type.IsInstanceOfType(key) ? key : XamlBindingHelper.ConvertValue(type, key);
}
