using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>Identifies a dependency property. No coercion, no value sources: local value, then default.</summary>
public sealed class DependencyProperty
{
	static readonly Dictionary<(Type, string), DependencyProperty> _registry =
		new Dictionary<(Type, string), DependencyProperty>();

	DependencyProperty(string name, Type propertyType, Type ownerType, PropertyMetadata metadata, bool attached)
	{
		Name = name;
		PropertyType = propertyType;
		OwnerType = ownerType;
		Metadata = metadata;
		IsAttached = attached;
	}

	public static object UnsetValue { get; } = new UnsetValueType();

	internal string Name { get; }

	internal Type PropertyType { get; }

	internal Type OwnerType { get; }

	internal bool IsAttached { get; }

	internal PropertyMetadata Metadata { get; }

	public static DependencyProperty Register(
		string name, Type propertyType, Type ownerType, PropertyMetadata typeMetadata) =>
		Create(name, propertyType, ownerType, typeMetadata, false);

	public static DependencyProperty RegisterAttached(
		string name, Type propertyType, Type ownerType, PropertyMetadata defaultMetadata) =>
		Create(name, propertyType, ownerType, defaultMetadata, true);

	public PropertyMetadata GetMetadata(Type forType)
	{
		if (forType == null) throw new ArgumentNullException(nameof(forType));
		return Metadata;
	}

	static DependencyProperty Create(
		string name, Type propertyType, Type ownerType, PropertyMetadata? metadata, bool attached)
	{
		if (name == null) throw new ArgumentNullException(nameof(name));
		if (propertyType == null) throw new ArgumentNullException(nameof(propertyType));
		if (ownerType == null) throw new ArgumentNullException(nameof(ownerType));
		metadata ??= new PropertyMetadata(null!);
		lock (_registry)
		{
			// A second registration of the same name for the owner replaces the first, as the Xaml Controls Gallery needs
			// (SampleCodePresenter registers "Substitutions" with ControlExample as owner, next to ControlExample itself).
			var dp = new DependencyProperty(name, propertyType, ownerType, metadata, attached);
			_registry[(ownerType, name)] = dp;
			return dp;
		}
	}

	internal object? DefaultFor(DependencyObject owner)
	{
		if (Metadata.CreateDefaultValueCallback != null)
			return Metadata.CreateDefaultValueCallback();
		if (Metadata.DefaultValue == null && PropertyType.IsValueType && Nullable.GetUnderlyingType(PropertyType) == null)
			return Activator.CreateInstance(PropertyType);
		return Metadata.DefaultValue;
	}

	internal bool IsValid(object? value)
	{
		if (value == null)
			return !PropertyType.IsValueType || Nullable.GetUnderlyingType(PropertyType) != null;
		return PropertyType.IsInstanceOfType(value);
	}

	public override string ToString() => OwnerType.Name + "." + Name;

	sealed class UnsetValueType
	{
		public override string ToString() => "{DependencyProperty.UnsetValue}";
	}
}
