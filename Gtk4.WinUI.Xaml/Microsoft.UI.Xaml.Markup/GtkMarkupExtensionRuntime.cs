using System;
using System.ComponentModel;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>
/// The entry point of the generated code for custom markup extensions. Not part of the WinUI API (hidden, and exempt
/// from the conformance test through <see cref="GtkGeneratedHookAttribute"/>): the real framework calls
/// <c>ProvideValue</c> itself while it loads the XAML.
/// </summary>
[GtkGeneratedHook]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class GtkMarkupExtensionRuntime
{
	/// <summary>
	/// The value of <paramref name="extension"/> for <paramref name="property"/> of <paramref name="target"/> (both
	/// null when the value is not assigned to a property), converted to <paramref name="valueType"/>.
	/// </summary>
	public static object? ProvideValue(
		object extension, object? target, Type? declaringType, string? property, Type valueType, object? root)
	{
		object? value = extension;
		if (extension is MarkupExtension markup)
		{
#if GTK4_UWP
			throw new NotSupportedException("Markup extensions are not supported in the UWP layer yet.");
#else
			var targetProperty = declaringType == null || property == null
				? null : new ProvideValueTargetProperty(declaringType, property, valueType);
			value = markup.ProvideValueCore(new ServiceProvider(target, targetProperty, root));
#endif
		}
		return Convert(value, valueType);
	}

	static object? Convert(object? value, Type valueType)
	{
		if (value == null || valueType == typeof(object) || valueType.IsInstanceOfType(value))
			return value;
		return XamlBindingHelper.ConvertValue(Nullable.GetUnderlyingType(valueType) ?? valueType, value);
	}

	sealed class ServiceProvider : IXamlServiceProvider, IProvideValueTarget, IRootObjectProvider, IXamlTypeResolver
	{
		readonly object? _target;
		readonly ProvideValueTargetProperty? _property;
		readonly object? _root;

		internal ServiceProvider(object? target, ProvideValueTargetProperty? property, object? root)
		{
			_target = target;
			_property = property;
			_root = root;
		}

		public object TargetObject => _target!;

		public object TargetProperty => _property!;

		public object RootObject => _root!;

		/// <summary>IProvideValueTarget, IRootObjectProvider and IXamlTypeResolver; IUriContext is not provided.</summary>
		public object GetService(Type type)
		{
			if (type == null) throw new ArgumentNullException(nameof(type));
			if (type == typeof(IProvideValueTarget) || type == typeof(IXamlServiceProvider)) return this;
			if (type == typeof(IRootObjectProvider)) return _root == null ? null! : this;
			if (type == typeof(IXamlTypeResolver)) return this;
			return null!;
		}

		public Type Resolve(string qualifiedTypeName)
		{
			if (qualifiedTypeName == null) throw new ArgumentNullException(nameof(qualifiedTypeName));
			return XamlTypeCatalog.FindByFullName(qualifiedTypeName.Trim(), false)
				?? throw new XamlParseException($"Cannot resolve the type '{qualifiedTypeName}'.");
		}
	}
}
