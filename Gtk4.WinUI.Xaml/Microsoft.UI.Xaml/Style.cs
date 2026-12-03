using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>A base for the members of a <see cref="Style"/>'s setter list.</summary>
public class SetterBase : DependencyObject
{
	internal SetterBase()
	{
	}

	public bool IsSealed { get; private set; }

	internal void SealCore() => IsSealed = true;

	internal void ThrowIfSealed()
	{
		if (IsSealed)
			throw new InvalidOperationException("A sealed setter cannot be changed.");
	}
}

/// <summary>Sets a dependency property on the target of a style, or (with <see cref="Target"/>) in a visual state.</summary>
public sealed class Setter : SetterBase
{
	public Setter()
	{
	}

	public Setter(DependencyProperty targetProperty, object value)
	{
		Property = targetProperty;
		Value = value;
	}

	public static DependencyProperty ValueProperty { get; } = DependencyProperty.Register(
		nameof(Value), typeof(object), typeof(Setter), new PropertyMetadata(null!));

	/// <summary>A Fluent theme resource key: a visual state resolves it for the theme of its target on activation.</summary>
	internal string? ThemeKey { get; set; }

	DependencyProperty? _property;
	TargetPropertyPath? _target;

	public DependencyProperty Property
	{
		get => _property!;
		set
		{
			ThrowIfSealed();
			_property = value;
		}
	}

	public object Value
	{
		get
		{
			object value = GetValue(ValueProperty);
			return value;
		}
		set
		{
			ThrowIfSealed();
			SetValue(ValueProperty, value);
		}
	}

	/// <summary>The target of a setter inside a visual state: <c>Name.Property</c> in XAML.</summary>
	public TargetPropertyPath Target
	{
		get => _target!;
		set
		{
			ThrowIfSealed();
			_target = value;
		}
	}
}

public sealed class TargetPropertyPath
{
	public TargetPropertyPath()
	{
	}

	public TargetPropertyPath(DependencyProperty targetProperty)
	{
		Path = new PropertyPath(targetProperty.ToString());
		Resolved = targetProperty;
	}

	public PropertyPath Path { get; set; } = null!;

	public object Target { get; set; } = null!;

	/// <summary>The property this path names when it was built from a dependency property.</summary>
	internal DependencyProperty? Resolved { get; }
}

public sealed class SetterBaseCollection : IList<SetterBase>
{
	readonly List<SetterBase> _items = new List<SetterBase>();

	public SetterBaseCollection()
	{
	}

	public bool IsSealed { get; private set; }

	internal void SealCore()
	{
		IsSealed = true;
		foreach (var item in _items)
			item.SealCore();
	}

	void Mutate()
	{
		if (IsSealed)
			throw new InvalidOperationException("A sealed style cannot be changed.");
	}

	static SetterBase Check(SetterBase item) => item ?? throw new ArgumentNullException(nameof(item));

	public int Count => _items.Count;

	public bool IsReadOnly => IsSealed;

	public SetterBase this[int index]
	{
		get => _items[index];
		set
		{
			Mutate();
			_items[index] = Check(value);
		}
	}

	public void Add(SetterBase item)
	{
		Mutate();
		_items.Add(Check(item));
	}

	public void Insert(int index, SetterBase item)
	{
		Mutate();
		_items.Insert(index, Check(item));
	}

	public void RemoveAt(int index)
	{
		Mutate();
		_items.RemoveAt(index);
	}

	public bool Remove(SetterBase item)
	{
		Mutate();
		return _items.Remove(item);
	}

	public void Clear()
	{
		Mutate();
		_items.Clear();
	}

	public int IndexOf(SetterBase item) => _items.IndexOf(item);

	public bool Contains(SetterBase item) => _items.Contains(item);

	public void CopyTo(SetterBase[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<SetterBase> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A set of property values for the elements of a target type, optionally based on another style.</summary>
[Markup.ContentProperty(Name = "Setters")]
public sealed class Style : DependencyObject
{
	Style? _basedOn;
	Type? _targetType;

	public Style()
	{
	}

	public Style(Type targetType)
	{
		_targetType = targetType;
	}

	public Style BasedOn
	{
		get => _basedOn!;
		set
		{
			if (IsSealed)
				throw new InvalidOperationException("A sealed style cannot be changed.");
			for (var s = value; s != null; s = s._basedOn)
				if (ReferenceEquals(s, this))
					throw new InvalidOperationException("A style cannot be based on itself.");
			_basedOn = value;
		}
	}

	public bool IsSealed { get; private set; }

	public SetterBaseCollection Setters { get; } = new SetterBaseCollection();

	public Type TargetType
	{
		get => _targetType!;
		set
		{
			if (IsSealed)
				throw new InvalidOperationException("A sealed style cannot be changed.");
			_targetType = value;
		}
	}

	/// <summary>Makes the style read-only (it is sealed the first time it is applied).</summary>
	public void Seal()
	{
		if (IsSealed)
			return;
		IsSealed = true;
		Setters.SealCore();
		_basedOn?.Seal();
	}

	/// <summary>The setters in force, the base style's first: a derived setter on the same property replaces it.</summary>
	internal Dictionary<DependencyProperty, Setter> Flatten()
	{
		var chain = new List<Style>();
		for (var s = this; s != null; s = s._basedOn)
			chain.Add(s);
		var result = new Dictionary<DependencyProperty, Setter>();
		for (int i = chain.Count - 1; i >= 0; i--)
			foreach (var item in chain[i].Setters)
				if (item is Setter setter && setter.Property != null && setter.Target == null)
					result[setter.Property] = setter;
		return result;
	}
}
