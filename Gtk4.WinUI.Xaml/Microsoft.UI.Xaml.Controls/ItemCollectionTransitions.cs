using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public enum ItemCollectionTransitionOperation
{
	Add = 0,
	Remove = 1,
	Move = 2,
}

[Flags]
public enum ItemCollectionTransitionTriggers
{
	CollectionChangeAdd = 1,
	CollectionChangeRemove = 2,
	CollectionChangeReset = 4,
	LayoutTransition = 8,
}

/// <summary>
/// One element entering, leaving or moving in an <see cref="ItemsRepeater"/> (or <see cref="ItemsView"/>). A provider
/// <see cref="Start"/>s it and completes the returned <see cref="ItemCollectionTransitionProgress"/> when its
/// animation is done.
/// </summary>
public sealed class ItemCollectionTransition
{
	ItemCollectionTransitionProgress? _progress;

	internal ItemCollectionTransition(
		ItemCollectionTransitionProvider provider, UIElement element, ItemCollectionTransitionOperation operation,
		ItemCollectionTransitionTriggers triggers, Rect oldBounds, Rect newBounds)
	{
		Provider = provider;
		Element = element;
		Operation = operation;
		Triggers = triggers;
		OldBounds = oldBounds;
		NewBounds = newBounds;
	}

	public bool HasStarted => _progress != null;

	public Rect NewBounds { get; }

	public Rect OldBounds { get; }

	public ItemCollectionTransitionOperation Operation { get; }

	public ItemCollectionTransitionTriggers Triggers { get; }

	internal ItemCollectionTransitionProvider Provider { get; }

	internal UIElement Element { get; }

	/// <summary>Starts the transition; starting it again returns the same progress.</summary>
	public ItemCollectionTransitionProgress Start() =>
		_progress ??= new ItemCollectionTransitionProgress(this);
}

public sealed class ItemCollectionTransitionProgress
{
	bool _completed;

	internal ItemCollectionTransitionProgress(ItemCollectionTransition transition)
	{
		Transition = transition;
	}

	public UIElement Element => Transition.Element;

	public ItemCollectionTransition Transition { get; }

	/// <summary>Reports the transition done: the provider raises TransitionCompleted (once).</summary>
	public void Complete()
	{
		if (_completed)
			return;
		_completed = true;
		Transition.Provider.OnCompleted(Transition);
	}
}

public sealed class ItemCollectionTransitionCompletedEventArgs
{
	internal ItemCollectionTransitionCompletedEventArgs(ItemCollectionTransition transition)
	{
		Transition = transition;
	}

	public UIElement Element => Transition.Element;

	public ItemCollectionTransition Transition { get; }
}

/// <summary>
/// Animates the elements of an items repeater as items are added and removed and as the layout moves them. The
/// repeater queues one <see cref="ItemCollectionTransition"/> per element after the layout of a pass
/// (<see cref="QueueTransition"/>); the provider asks <see cref="ShouldAnimateCore"/> for each (true here) and hands
/// those it accepts to <see cref="StartTransitions"/>, which in this base class starts each at once and completes it
/// at once: the layer has no animation engine, so a derived provider that animates does so with its own timeline and
/// completes the progress when it ends. A removed element is detached when the item goes, before its transition runs.
/// </summary>
public class ItemCollectionTransitionProvider
{
	readonly List<ItemCollectionTransition> _queue = new List<ItemCollectionTransition>();
	TypedEventHandler<ItemCollectionTransitionProvider, ItemCollectionTransitionCompletedEventArgs>? _completed;

	public ItemCollectionTransitionProvider()
	{
	}

	public event TypedEventHandler<ItemCollectionTransitionProvider, ItemCollectionTransitionCompletedEventArgs>
		TransitionCompleted
	{
		add => _completed += value;
		remove => _completed -= value;
	}

	public bool ShouldAnimate(ItemCollectionTransition transition)
	{
		if (transition == null)
			throw new ArgumentNullException(nameof(transition));
		return ShouldAnimateCore(transition);
	}

	/// <summary>Queues a transition; the repeater starts the queued ones once its layout pass has finished.</summary>
	public void QueueTransition(ItemCollectionTransition transition)
	{
		if (transition == null)
			throw new ArgumentNullException(nameof(transition));
		_queue.Add(transition);
	}

	protected virtual bool ShouldAnimateCore(ItemCollectionTransition transition) => true;

	protected virtual void StartTransitions(IList<ItemCollectionTransition> transitions)
	{
		foreach (var transition in transitions)
			transition.Start().Complete();
	}

	internal ItemCollectionTransition Create(
		UIElement element, ItemCollectionTransitionOperation operation, ItemCollectionTransitionTriggers triggers,
		Rect oldBounds, Rect newBounds) =>
		new ItemCollectionTransition(this, element, operation, triggers, oldBounds, newBounds);

	/// <summary>Starts the queued transitions the provider accepts.</summary>
	internal void Flush()
	{
		if (_queue.Count == 0)
			return;
		var batch = _queue.ToList();
		_queue.Clear();
		var accepted = batch.Where(ShouldAnimate).ToList();
		if (accepted.Count > 0)
			StartTransitions(accepted);
	}

	internal void OnCompleted(ItemCollectionTransition transition) =>
		_completed?.Invoke(this, new ItemCollectionTransitionCompletedEventArgs(transition));
}

/// <summary>The provider of <see cref="LinedFlowLayout"/>: here the base behaviour, with no animation.</summary>
public class LinedFlowLayoutItemCollectionTransitionProvider : ItemCollectionTransitionProvider
{
	public LinedFlowLayoutItemCollectionTransitionProvider()
	{
	}
}
