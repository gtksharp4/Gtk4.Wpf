using System;

namespace Microsoft.UI.Xaml.Data;

/// <summary>A property a type exposes to bindings without reflection (the AOT-friendly path of WinUI).</summary>
public interface ICustomProperty
{
	bool CanRead { get; }

	bool CanWrite { get; }

	string Name { get; }

	Type Type { get; }

	object GetValue(object target);

	void SetValue(object target, object value);

	object GetIndexedValue(object target, object index);

	void SetIndexedValue(object target, object value, object index);
}

/// <summary>
/// An object that describes its own properties to the binding engine. A binding path step on such an object is
/// resolved through <see cref="GetCustomProperty(string)"/> (or <see cref="GetIndexedProperty(string, Type)"/> for an
/// indexer) before any reflection is tried.
/// </summary>
public interface ICustomPropertyProvider
{
	Type Type { get; }

	ICustomProperty GetCustomProperty(string name);

	ICustomProperty GetIndexedProperty(string name, Type type);

	string GetStringRepresentation();
}

/// <summary>A property described by delegates, as the source generator of a bindable type produces it.</summary>
public sealed class BindableCustomProperty : ICustomProperty
{
	readonly Func<object, object>? _getValue;
	readonly Action<object, object>? _setValue;
	readonly Func<object, object, object>? _getIndexedValue;
	readonly Action<object, object, object>? _setIndexedValue;

	public BindableCustomProperty(
		bool canRead, bool canWrite, string name, Type type, Func<object, object> getValue,
		Action<object, object> setValue, Func<object, object, object> getIndexedValue,
		Action<object, object, object> setIndexedValue)
	{
		CanRead = canRead;
		CanWrite = canWrite;
		Name = name;
		Type = type;
		_getValue = getValue;
		_setValue = setValue;
		_getIndexedValue = getIndexedValue;
		_setIndexedValue = setIndexedValue;
	}

	public bool CanRead { get; }

	public bool CanWrite { get; }

	public string Name { get; }

	public Type Type { get; }

	public object GetValue(object target) =>
		CanRead && _getValue != null ? _getValue(target) : throw new InvalidOperationException(
			"The property '" + Name + "' cannot be read.");

	public void SetValue(object target, object value)
	{
		if (!CanWrite || _setValue == null)
			throw new InvalidOperationException("The property '" + Name + "' cannot be written.");
		_setValue(target, value);
	}

	public object GetIndexedValue(object target, object index) =>
		CanRead && _getIndexedValue != null ? _getIndexedValue(target, index) : throw new InvalidOperationException(
			"The indexer '" + Name + "' cannot be read.");

	public void SetIndexedValue(object target, object value, object index)
	{
		if (!CanWrite || _setIndexedValue == null)
			throw new InvalidOperationException("The indexer '" + Name + "' cannot be written.");
		_setIndexedValue(target, value, index);
	}
}

/// <summary>
/// Implemented by a type that hands out its properties as <see cref="BindableCustomProperty"/>. The binding engine
/// treats such an object like an <see cref="ICustomPropertyProvider"/>: a name is looked up with
/// <see cref="GetProperty(string)"/>, an indexer with <see cref="GetProperty(Type)"/> (by index parameter type).
/// </summary>
public interface IBindableCustomPropertyImplementation
{
	BindableCustomProperty GetProperty(string name);

	BindableCustomProperty GetProperty(Type indexParameterType);
}
