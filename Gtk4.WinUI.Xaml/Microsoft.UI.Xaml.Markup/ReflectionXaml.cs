using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>An <see cref="IXamlType"/> answered by reflection over a CLR type.</summary>
sealed class ReflectionXamlType : IXamlType
{
	readonly Type _type;

	public ReflectionXamlType(Type type)
	{
		_type = type;
	}

	public IXamlType BaseType => _type.BaseType == null ? null! : new ReflectionXamlType(_type.BaseType);

	public IXamlType BoxedType =>
		Nullable.GetUnderlyingType(_type) is { } inner ? new ReflectionXamlType(inner) : null!;

	public IXamlMember ContentProperty =>
		XamlTypeCatalog.ContentProperty(_type) is { } p ? new ReflectionXamlMember(p, null) : null!;

	public string FullName => _type.FullName ?? _type.Name;

	public bool IsArray => _type.IsArray;

	public bool IsBindable => _type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "BindableAttribute");

	public bool IsCollection => XamlTypeCatalog.IsCollection(_type);

	public bool IsConstructible =>
		_type.IsValueType || (!_type.IsAbstract && !_type.IsInterface && _type.GetConstructor(Type.EmptyTypes) != null);

	public bool IsDictionary => XamlTypeCatalog.IsDictionary(_type);

	/// <summary>The layer has no <c>MarkupExtension</c> base class, so no type is a markup extension.</summary>
	public bool IsMarkupExtension => false;

	public IXamlType ItemType => IsCollection ? new ReflectionXamlType(XamlTypeCatalog.ItemType(_type)) : null!;

	public IXamlType KeyType =>
		XamlTypeCatalog.DictionaryInterface(_type) is { } d ? new ReflectionXamlType(d.GetGenericArguments()[0]) : null!;

	public Type UnderlyingType => _type;

	public object ActivateInstance()
	{
		if (!IsConstructible)
			throw new InvalidOperationException(FullName + " cannot be created without arguments.");
		return Activator.CreateInstance(_type)!;
	}

	public object CreateFromString(string value) => XamlBindingHelper.ConvertValue(_type, value);

	public IXamlMember GetMember(string name)
	{
		var property = XamlTypeCatalog.FindProperty(_type, name);
		if (property != null)
			return new ReflectionXamlMember(property, null);
		const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;
		var setter = _type.GetMethods(flags).FirstOrDefault(m => m.Name == "Set" + name && m.GetParameters().Length == 2);
		var getter = _type.GetMethods(flags).FirstOrDefault(m => m.Name == "Get" + name && m.GetParameters().Length == 1);
		return setter == null && getter == null ? null! : new ReflectionXamlMember(null, _type, name, getter, setter);
	}

	public void AddToVector(object instance, object value) => XamlTypeCatalog.AddItem(instance, value);

	public void AddToMap(object instance, object key, object value) => XamlTypeCatalog.AddEntry(instance, key, value);

	/// <summary>Nothing to run: the CLR initialises the type's statics when it is first used.</summary>
	public void RunInitializer()
	{
	}
}

/// <summary>An <see cref="IXamlMember"/> answered by reflection: a property or an attached property.</summary>
sealed class ReflectionXamlMember : IXamlMember
{
	readonly PropertyInfo? _property;
	readonly Type _owner;
	readonly MethodInfo? _getter;
	readonly MethodInfo? _setter;

	public ReflectionXamlMember(PropertyInfo? property, Type? owner, string? name = null, MethodInfo? getter = null,
		MethodInfo? setter = null)
	{
		_property = property;
		_owner = property?.DeclaringType ?? owner!;
		Name = property?.Name ?? name!;
		_getter = getter;
		_setter = setter;
	}

	public string Name { get; }

	public bool IsAttachable => _property == null;

	public bool IsDependencyProperty => XamlTypeCatalog.FindDependencyProperty(_owner, Name) != null;

	public bool IsReadOnly => _property != null ? _property.SetMethod is not { IsPublic: true } : _setter == null;

	public IXamlType TargetType => new ReflectionXamlType(
		_property == null ? (_setter ?? _getter)!.GetParameters()[0].ParameterType : _owner);

	public IXamlType Type => new ReflectionXamlType(
		_property?.PropertyType ?? _setter?.GetParameters()[1].ParameterType ?? _getter!.ReturnType);

	public object GetValue(object instance) =>
		(_property != null ? _property.GetValue(instance) : _getter?.Invoke(null, new[] { instance }))!;

	public void SetValue(object instance, object value)
	{
		if (_property != null)
			_property.SetValue(instance, value);
		else if (_setter != null)
			_setter.Invoke(null, new[] { instance, value });
		else
			throw new InvalidOperationException(Name + " is read-only.");
	}
}
