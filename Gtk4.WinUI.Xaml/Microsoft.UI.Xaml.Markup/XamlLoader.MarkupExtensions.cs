using System;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;

namespace Microsoft.UI.Xaml.Markup;

sealed partial class XamlLoader
{
	// The object and property being assigned while an extension is evaluated, for ProvideValueTarget.
	(object Target, Member Member)? _extensionTarget;

	static Type? DeclaringTypeOf(Member? member) =>
		member == null ? null : member.Property?.DeclaringType ?? member.Setter?.DeclaringType ?? member.Dp?.OwnerType;

	static bool IsCustomExtensionName(string name, XElement ctx)
	{
		int colon = name.IndexOf(':');
		if (colon < 0)
			return false;
		var ns = ctx.GetNamespaceOfPrefix(name.Substring(0, colon));
		return ns != null && ns.NamespaceName != XamlTypeCatalog.XamlNs;
	}

	/// <summary>
	/// <c>{prefix:Name ...}</c>: constructs the markup extension (positional arguments are string constructor
	/// arguments), sets its named properties and returns its provided value converted to <paramref name="type"/>.
	/// XamlReader has no root object, so IRootObjectProvider is not offered.
	/// </summary>
	object? EvaluateCustomExtension(ExtensionText ext, Type type, XElement ctx)
	{
		int colon = ext.Name.IndexOf(':');
		var ns = ctx.GetNamespaceOfPrefix(ext.Name.Substring(0, colon))!;
		string local = ext.Name.Substring(colon + 1);
		var extensionType = XamlTypeCatalog.Find(ns.NamespaceName, local) ?? XamlTypeCatalog.Find(ns.NamespaceName, local + "Extension")
			?? throw Fail(ctx, "The markup extension '" + ext.Name + "' was not found.");
		if (!typeof(MarkupExtension).IsAssignableFrom(extensionType))
			throw Fail(ctx, "The type '" + extensionType.FullName + "' is not a markup extension.");
		object instance;
		try
		{
			instance = Activator.CreateInstance(extensionType, ext.Positional.Cast<object>().ToArray())!;
		}
		catch (MissingMethodException)
		{
			throw Fail(ctx, "The markup extension '" + extensionType.Name + "' has no constructor taking "
				+ ext.Positional.Count + " string argument(s).");
		}
		var saved = _extensionTarget;
		_extensionTarget = null;
		try
		{
			foreach (var n in ext.Named)
			{
				var property = extensionType.GetProperty(n.Key, BindingFlags.Public | BindingFlags.Instance);
				if (property == null || !property.CanWrite)
					throw Fail(ctx, "The property '" + n.Key + "' was not found on the markup extension '"
						+ extensionType.Name + "'.");
				string trimmed = n.Value.Trim();
				property.SetValue(instance, IsExtension(trimmed)
					? Evaluate(ParseExtension(trimmed), ExtensionName(ParseExtension(trimmed), ctx), property.PropertyType, ctx)
					: ConvertText(n.Value, property.PropertyType, ctx));
			}
		}
		finally
		{
			_extensionTarget = saved;
		}
		var target = saved;
		try
		{
			return GtkMarkupExtensionRuntime.ProvideValue(
				instance, target?.Target, DeclaringTypeOf(target?.Member), target?.Member.Name, type, null);
		}
		catch (XamlParseException e)
		{
			throw Fail(ctx, e.Message, e);
		}
	}
}
