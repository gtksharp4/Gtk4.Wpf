using System;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>An XML namespace and the CLR namespace it maps to, as a metadata provider reports it.</summary>
public struct XmlnsDefinition
{
	public XmlnsDefinition(string _XmlNamespace, string _Namespace)
	{
		XmlNamespace = _XmlNamespace;
		Namespace = _Namespace;
	}

	public string XmlNamespace;

	public string Namespace;
}

/// <summary>Maps type names and CLR types to <see cref="IXamlType"/> descriptions (the app's type information).</summary>
public interface IXamlMetadataProvider
{
	IXamlType GetXamlType(Type type);

	IXamlType GetXamlType(string fullName);

	XmlnsDefinition[] GetXmlnsDefinitions();
}

/// <summary>Describes a type for the XAML parser: how to create it, fill it and find its members.</summary>
public interface IXamlType
{
	IXamlType BaseType { get; }

	IXamlType BoxedType { get; }

	IXamlMember ContentProperty { get; }

	string FullName { get; }

	bool IsArray { get; }

	bool IsBindable { get; }

	bool IsCollection { get; }

	bool IsConstructible { get; }

	bool IsDictionary { get; }

	bool IsMarkupExtension { get; }

	IXamlType ItemType { get; }

	IXamlType KeyType { get; }

	Type UnderlyingType { get; }

	object ActivateInstance();

	object CreateFromString(string value);

	IXamlMember GetMember(string name);

	void AddToVector(object instance, object value);

	void AddToMap(object instance, object key, object value);

	void RunInitializer();
}

/// <summary>Describes a property of an <see cref="IXamlType"/> for the XAML parser.</summary>
public interface IXamlMember
{
	bool IsAttachable { get; }

	bool IsDependencyProperty { get; }

	bool IsReadOnly { get; }

	string Name { get; }

	IXamlType TargetType { get; }

	IXamlType Type { get; }

	object GetValue(object instance);

	void SetValue(object instance, object value);
}

/// <summary>Tests a conditional XAML predicate (the <c>?</c> namespace syntax).</summary>
public interface IXamlCondition
{
	bool Evaluate(string argument);
}

/// <summary>Connects the named elements and event handlers of loaded XAML to a component.</summary>
public interface IComponentConnector
{
	void Connect(int connectionId, object target);

	IComponentConnector GetBindingConnector(int connectionId, object target);
}
