using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>The base of the triggers of <see cref="FrameworkElement.Triggers"/>; <see cref="EventTrigger"/> is the one kind.</summary>
public class TriggerBase : DependencyObject
{
	internal TriggerBase()
	{
	}

	/// <summary>The trigger was added to the collection of <paramref name="element"/>.</summary>
	internal virtual void Attach(FrameworkElement element)
	{
	}

	internal virtual void Detach(FrameworkElement element)
	{
	}
}

/// <summary>The base of the actions a trigger runs; <see cref="Media.Animation.BeginStoryboard"/> is the one kind.</summary>
public class TriggerAction : DependencyObject
{
	internal TriggerAction()
	{
	}

	/// <summary>Runs the action for the element whose trigger fired.</summary>
	internal virtual void Invoke(FrameworkElement element)
	{
	}
}

/// <summary>The triggers of an element; adding one attaches it to the element, removing it detaches it.</summary>
public sealed class TriggerCollection : IList<TriggerBase>
{
	readonly List<TriggerBase> _items = new List<TriggerBase>();
	readonly FrameworkElement _owner;

	internal TriggerCollection(FrameworkElement owner)
	{
		_owner = owner;
	}

	static TriggerBase Check(TriggerBase item) => item ?? throw new ArgumentNullException(nameof(item));

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public TriggerBase this[int index]
	{
		get => _items[index];
		set
		{
			Check(value);
			_items[index].Detach(_owner);
			_items[index] = value;
			value.Attach(_owner);
		}
	}

	public void Add(TriggerBase item)
	{
		_items.Add(Check(item));
		item.Attach(_owner);
	}

	public void Insert(int index, TriggerBase item)
	{
		_items.Insert(index, Check(item));
		item.Attach(_owner);
	}

	public void RemoveAt(int index)
	{
		var item = _items[index];
		_items.RemoveAt(index);
		item.Detach(_owner);
	}

	public bool Remove(TriggerBase item)
	{
		if (!_items.Remove(item))
			return false;
		item.Detach(_owner);
		return true;
	}

	public void Clear()
	{
		var items = _items.ToArray();
		_items.Clear();
		foreach (var item in items)
			item.Detach(_owner);
	}

	public int IndexOf(TriggerBase item) => _items.IndexOf(item);

	public bool Contains(TriggerBase item) => _items.Contains(item);

	public void CopyTo(TriggerBase[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<TriggerBase> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>The actions of an <see cref="EventTrigger"/>, run in order when it fires.</summary>
public sealed class TriggerActionCollection : IList<TriggerAction>
{
	readonly List<TriggerAction> _items = new List<TriggerAction>();

	public TriggerActionCollection()
	{
	}

	static TriggerAction Check(TriggerAction item) => item ?? throw new ArgumentNullException(nameof(item));

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public TriggerAction this[int index]
	{
		get => _items[index];
		set => _items[index] = Check(value);
	}

	public void Add(TriggerAction item) => _items.Add(Check(item));

	public void Insert(int index, TriggerAction item) => _items.Insert(index, Check(item));

	public void RemoveAt(int index) => _items.RemoveAt(index);

	public bool Remove(TriggerAction item) => _items.Remove(item);

	public void Clear() => _items.Clear();

	public int IndexOf(TriggerAction item) => _items.IndexOf(item);

	public bool Contains(TriggerAction item) => _items.Contains(item);

	public void CopyTo(TriggerAction[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<TriggerAction> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Runs its <see cref="Actions"/> when the element it belongs to raises <see cref="RoutedEvent"/>. As in WinUI, the
/// only event it supports is <c>FrameworkElement.Loaded</c> (<c>RoutedEvent="Loaded"</c> in XAML); any other event is
/// rejected when it is assigned.
/// </summary>
[Markup.ContentProperty(Name = "Actions")]
public sealed class EventTrigger : TriggerBase
{
	TriggerActionCollection? _actions;
	RoutedEvent? _routedEvent;
	RoutedEventHandler? _handler;
	FrameworkElement? _attachedTo;

	public EventTrigger()
	{
	}

	public TriggerActionCollection Actions => _actions ??= new TriggerActionCollection();

	public RoutedEvent RoutedEvent
	{
		get => _routedEvent!;
		set
		{
			if (value != null && !value.Equals(FrameworkElement.LoadedEvent))
				throw new ArgumentException(
					"EventTrigger supports only FrameworkElement.Loaded, not " + value.Name + ".", nameof(value));
			_routedEvent = value;
		}
	}

	internal override void Attach(FrameworkElement element)
	{
		if (_attachedTo != null)
			Detach(_attachedTo);
		_attachedTo = element;
		_handler = (s, e) => Fire((FrameworkElement)s);
		element.Loaded += _handler;
	}

	internal override void Detach(FrameworkElement element)
	{
		if (_handler == null || !ReferenceEquals(_attachedTo, element))
			return;
		element.Loaded -= _handler;
		_handler = null;
		_attachedTo = null;
	}

	void Fire(FrameworkElement element)
	{
		if (_routedEvent == null)
			return;
		foreach (var action in Actions)
			action.Invoke(element);
	}
}
