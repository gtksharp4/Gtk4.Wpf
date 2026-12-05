using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public enum SwipeMode
{
	Reveal = 0,
	Execute = 1,
}

public enum SwipeBehaviorOnInvoked
{
	Auto = 0,
	Close = 1,
	RemainOpen = 2,
}

public sealed class SwipeItemInvokedEventArgs
{
	internal SwipeItemInvokedEventArgs(SwipeControl control)
	{
		SwipeControl = control;
	}

	public SwipeControl SwipeControl { get; }
}

/// <summary>
/// One command of a swipe: Text and an IconSource on a Background. Invoking it raises <see cref="Invoked"/> and runs
/// <see cref="Command"/> (when it can execute).
/// </summary>
public class SwipeItem : DependencyObject
{
	TypedEventHandler<SwipeItem, SwipeItemInvokedEventArgs>? _invoked;

	public SwipeItem()
	{
	}

	public static DependencyProperty BackgroundProperty { get; } = DependencyProperty.Register(
		nameof(Background), typeof(Brush), typeof(SwipeItem), new PropertyMetadata(null!, OnChanged));

	public static DependencyProperty BehaviorOnInvokedProperty { get; } = DependencyProperty.Register(
		nameof(BehaviorOnInvoked), typeof(SwipeBehaviorOnInvoked), typeof(SwipeItem),
		new PropertyMetadata(SwipeBehaviorOnInvoked.Auto));

	public static DependencyProperty CommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(CommandParameter), typeof(object), typeof(SwipeItem), new PropertyMetadata(null!));

	public static DependencyProperty CommandProperty { get; } = DependencyProperty.Register(
		nameof(Command), typeof(ICommand), typeof(SwipeItem), new PropertyMetadata(null!));

	public static DependencyProperty ForegroundProperty { get; } = DependencyProperty.Register(
		nameof(Foreground), typeof(Brush), typeof(SwipeItem), new PropertyMetadata(null!, OnChanged));

	public static DependencyProperty IconSourceProperty { get; } = DependencyProperty.Register(
		nameof(IconSource), typeof(IconSource), typeof(SwipeItem), new PropertyMetadata(null!, OnChanged));

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(SwipeItem), new PropertyMetadata(string.Empty, OnChanged));

	public Brush Background
	{
		get => (Brush)GetValue(BackgroundProperty);
		set => SetValue(BackgroundProperty, value);
	}

	/// <summary>
	/// What happens to the open swipe after the item is invoked: Auto closes it in Reveal mode and leaves it open in
	/// Execute mode; Close closes it; RemainOpen keeps it open.
	/// </summary>
	public SwipeBehaviorOnInvoked BehaviorOnInvoked
	{
		get => (SwipeBehaviorOnInvoked)GetValue(BehaviorOnInvokedProperty);
		set => SetValue(BehaviorOnInvokedProperty, value);
	}

	public ICommand Command
	{
		get => (ICommand)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	public object CommandParameter
	{
		get => GetValue(CommandParameterProperty);
		set => SetValue(CommandParameterProperty, value);
	}

	public Brush Foreground
	{
		get => (Brush)GetValue(ForegroundProperty);
		set => SetValue(ForegroundProperty, value);
	}

	public IconSource IconSource
	{
		get => (IconSource)GetValue(IconSourceProperty);
		set => SetValue(IconSourceProperty, value);
	}

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value ?? string.Empty);
	}

	public event TypedEventHandler<SwipeItem, SwipeItemInvokedEventArgs> Invoked
	{
		add => _invoked += value;
		remove => _invoked -= value;
	}

	/// <summary>Raised when a property that changes the item's look changed.</summary>
	internal event Action? LookChanged;

	internal void Invoke(SwipeControl owner)
	{
		_invoked?.Invoke(this, new SwipeItemInvokedEventArgs(owner));
		var command = Command;
		if (command != null && command.CanExecute(CommandParameter))
			command.Execute(CommandParameter);
	}

	static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((SwipeItem)d).LookChanged?.Invoke();
}

/// <summary>The items of one side of a <see cref="SwipeControl"/>, with the <see cref="SwipeMode"/> they use.</summary>
public class SwipeItems : DependencyObject, IList<SwipeItem>
{
	readonly List<SwipeItem> _list = new List<SwipeItem>();

	public SwipeItems()
	{
	}

	public static DependencyProperty ModeProperty { get; } = DependencyProperty.Register(
		nameof(Mode), typeof(SwipeMode), typeof(SwipeItems), new PropertyMetadata(SwipeMode.Reveal, OnModeChanged));

	/// <summary>Reveal shows the items and waits for a tap; Execute invokes the first item when the swipe is long.</summary>
	public SwipeMode Mode
	{
		get => (SwipeMode)GetValue(ModeProperty);
		set => SetValue(ModeProperty, value);
	}

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	[IndexerName("ListItem")]
	public SwipeItem this[int index]
	{
		get => _list[index];
		set
		{
			Unhook(_list[index]);
			_list[index] = value;
			Hook(value);
			Changed?.Invoke();
		}
	}

	/// <summary>Raised when the list or the look of an item changed.</summary>
	internal event Action? Changed;

	public int IndexOf(SwipeItem item) => _list.IndexOf(item);

	public void Insert(int index, SwipeItem item)
	{
		if (item == null) throw new ArgumentNullException(nameof(item));
		_list.Insert(index, item);
		Hook(item);
		Changed?.Invoke();
	}

	public void RemoveAt(int index)
	{
		Unhook(_list[index]);
		_list.RemoveAt(index);
		Changed?.Invoke();
	}

	public void Add(SwipeItem item) => Insert(_list.Count, item);

	public void Clear()
	{
		foreach (var item in _list)
			Unhook(item);
		_list.Clear();
		Changed?.Invoke();
	}

	public bool Contains(SwipeItem item) => _list.Contains(item);

	public void CopyTo(SwipeItem[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public bool Remove(SwipeItem item)
	{
		int index = _list.IndexOf(item);
		if (index < 0)
			return false;
		RemoveAt(index);
		return true;
	}

	public IEnumerator<SwipeItem> GetEnumerator() => _list.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	void Hook(SwipeItem item) => item.LookChanged += OnItemChanged;

	void Unhook(SwipeItem item) => item.LookChanged -= OnItemChanged;

	void OnItemChanged() => Changed?.Invoke();

	static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((SwipeItems)d).Changed?.Invoke();
}
