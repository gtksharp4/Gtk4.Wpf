using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>The base of the theme transitions an element plays when it enters, leaves or moves.</summary>
public class Transition : DependencyObject
{
	internal Transition()
	{
	}
}

/// <summary>
/// Animates an element that moves because layout changed: it slides from its old place to the new one over 400 ms, for an
/// element with this transition in <c>UIElement.Transitions</c> or a child of a panel that holds it. Staggering is stored only.
/// </summary>
public sealed class RepositionThemeTransition : Transition
{
	public RepositionThemeTransition()
	{
	}

	public static DependencyProperty IsStaggeringEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsStaggeringEnabled), typeof(bool), typeof(RepositionThemeTransition), new PropertyMetadata(true));

	/// <summary>Whether the transition staggers the elements it moves; stored only.</summary>
	public bool IsStaggeringEnabled
	{
		get => (bool)GetValue(IsStaggeringEnabledProperty);
		set => SetValue(IsStaggeringEnabledProperty, value);
	}
}

public sealed class TransitionCollection : IList<Transition>
{
	readonly List<Transition> _items = new List<Transition>();

	public TransitionCollection()
	{
	}

	static Transition Check(Transition item) => item ?? throw new ArgumentNullException(nameof(item));

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public Transition this[int index]
	{
		get => _items[index];
		set => _items[index] = Check(value);
	}

	public void Add(Transition item) => _items.Add(Check(item));

	public void Insert(int index, Transition item) => _items.Insert(index, Check(item));

	public void RemoveAt(int index) => _items.RemoveAt(index);

	public bool Remove(Transition item) => _items.Remove(item);

	public void Clear() => _items.Clear();

	public int IndexOf(Transition item) => _items.IndexOf(item);

	public bool Contains(Transition item) => _items.Contains(item);

	public void CopyTo(Transition[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<Transition> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
