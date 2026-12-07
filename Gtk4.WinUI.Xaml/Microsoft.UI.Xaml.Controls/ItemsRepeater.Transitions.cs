using System.Collections.Generic;
using System.Collections.Specialized;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// <see cref="ItemTransitionProvider"/>: after the layout of each pass the repeater queues a transition for every
/// element the pass added (Add), removed (Remove, bounds as last arranged) or whose arranged rectangle changed (Move,
/// trigger LayoutTransition), then lets the provider start them. The elements an items source change realizes
/// (the first population, a new source or template) are not transitions. See <see cref="ItemCollectionTransitionProvider"/>.
/// </summary>
public partial class ItemsRepeater
{
#if GTK4_UWP
	// Item transitions are WinUI 3 only: WinUI 2 has no ItemTransitionProvider.
	NotifyCollectionChangedAction? _trackingChange;

	void NoteAdded(UIElement element)
	{
	}

	void NoteRemoved(UIElement element)
	{
	}

	void AfterArrange()
	{
	}
#else
	readonly Dictionary<UIElement, Rect> _lastBounds = new Dictionary<UIElement, Rect>();
	readonly List<(UIElement Element, ItemCollectionTransitionOperation Operation, ItemCollectionTransitionTriggers Triggers, Rect Old)>
		_pendingChanges =
			new List<(UIElement, ItemCollectionTransitionOperation, ItemCollectionTransitionTriggers, Rect)>();
	NotifyCollectionChangedAction? _trackingChange;

	public static DependencyProperty ItemTransitionProviderProperty { get; } = DependencyProperty.Register(
		nameof(ItemTransitionProvider), typeof(ItemCollectionTransitionProvider), typeof(ItemsRepeater),
		new PropertyMetadata(null!));

	public ItemCollectionTransitionProvider ItemTransitionProvider
	{
		get => (ItemCollectionTransitionProvider)GetValue(ItemTransitionProviderProperty);
		set => SetValue(ItemTransitionProviderProperty, value);
	}

	static ItemCollectionTransitionTriggers? TriggerOf(NotifyCollectionChangedAction? action) => action switch
	{
		NotifyCollectionChangedAction.Add => ItemCollectionTransitionTriggers.CollectionChangeAdd,
		NotifyCollectionChangedAction.Remove => ItemCollectionTransitionTriggers.CollectionChangeRemove,
		NotifyCollectionChangedAction.Replace => ItemCollectionTransitionTriggers.CollectionChangeAdd,
		NotifyCollectionChangedAction.Reset => ItemCollectionTransitionTriggers.CollectionChangeReset,
		_ => null,
	};

	void NoteAdded(UIElement element)
	{
		if (ItemTransitionProvider != null && TriggerOf(_trackingChange) is { } trigger)
			_pendingChanges.Add((element, ItemCollectionTransitionOperation.Add, trigger, default));
	}

	void NoteRemoved(UIElement element)
	{
		var old = _lastBounds.TryGetValue(element, out var bounds) ? bounds : default;
		_lastBounds.Remove(element);
		_pendingChanges.RemoveAll(c => c.Element == element && c.Operation == ItemCollectionTransitionOperation.Add);
		if (ItemTransitionProvider != null && TriggerOf(_trackingChange) is { } trigger)
			_pendingChanges.Add((element, ItemCollectionTransitionOperation.Remove,
				_trackingChange == NotifyCollectionChangedAction.Reset ? trigger : ItemCollectionTransitionTriggers.CollectionChangeRemove,
				old));
	}

	static Rect ArrangedBounds(UIElement element)
	{
		var rect = element.Peer.ArrangeRect;
		return double.IsInfinity(rect.X) || double.IsInfinity(rect.Y) ? default : new Rect(rect.X, rect.Y, rect.Width, rect.Height);
	}

	void AfterArrange()
	{
		var provider = ItemTransitionProvider;
		var pending = _pendingChanges.ToArray();
		_pendingChanges.Clear();
		var added = new HashSet<UIElement>();
		foreach (var change in pending)
			if (change.Operation == ItemCollectionTransitionOperation.Add)
				added.Add(change.Element);
		var moves = new List<(UIElement, Rect, Rect)>();
		foreach (var element in _elements)
		{
			var bounds = ArrangedBounds(element);
			if (!added.Contains(element) && _lastBounds.TryGetValue(element, out var last) && last != bounds)
				moves.Add((element, last, bounds));
			_lastBounds[element] = bounds;
		}
		if (provider == null)
			return;
		foreach (var change in pending)
		{
			if (change.Operation == ItemCollectionTransitionOperation.Add && !_elements.Contains(change.Element))
				continue;
			bool add = change.Operation == ItemCollectionTransitionOperation.Add;
			provider.QueueTransition(provider.Create(
				change.Element, change.Operation, change.Triggers, change.Old,
				add ? ArrangedBounds(change.Element) : default));
		}
		foreach (var (element, old, now) in moves)
			provider.QueueTransition(provider.Create(
				element, ItemCollectionTransitionOperation.Move, ItemCollectionTransitionTriggers.LayoutTransition, old, now));
		provider.Flush();
	}
#endif
}
