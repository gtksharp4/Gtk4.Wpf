using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public delegate void DragItemsStartingEventHandler(object sender, DragItemsStartingEventArgs e);

/// <summary>Arguments of ListViewBase.DragItemsStarting; the layer has no drag and drop, so it is never raised.</summary>
public sealed class DragItemsStartingEventArgs
{
	public DragItemsStartingEventArgs()
	{
		Items = new List<object>();
		Data = new global::Windows.ApplicationModel.DataTransfer.DataPackage();
	}

	public bool Cancel { get; set; }

	public global::Windows.ApplicationModel.DataTransfer.DataPackage Data { get; }

	public IList<object> Items { get; }
}

/// <summary>
/// Arguments of ListViewBase.ContainerContentChanging. The layer realizes every container at once (no virtualization
/// and no recycling), so the event is raised once per container, in phase 0, when the container is prepared for its
/// item, and once more with InRecycleQueue set when the container is cleared. Callbacks registered for later phases run
/// at once, in phase order, after the handlers of phase 0.
/// </summary>
public sealed class ContainerContentChangingEventArgs
{
	readonly SortedDictionary<uint, TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs>> _callbacks =
		new SortedDictionary<uint, TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs>>();

	public ContainerContentChangingEventArgs()
	{
	}

	public bool Handled { get; set; }

	public bool InRecycleQueue { get; internal set; }

	public object Item { get; internal set; } = null!;

	public SelectorItem ItemContainer { get; internal set; } = null!;

	public int ItemIndex { get; internal set; }

	public uint Phase { get; internal set; }

	public void RegisterUpdateCallback(TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs> callback) =>
		RegisterUpdateCallback(Phase + 1, callback);

	public void RegisterUpdateCallback(
		uint callbackPhase, TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs> callback)
	{
		if (callback == null) throw new ArgumentNullException(nameof(callback));
		if (callbackPhase <= Phase)
			throw new ArgumentException("The phase must come after the current phase.", nameof(callbackPhase));
		_callbacks.TryGetValue(callbackPhase, out var existing);
		_callbacks[callbackPhase] = existing + callback;
	}

	internal void RunCallbacks(ListViewBase sender)
	{
		while (_callbacks.Count > 0)
		{
			var next = _callbacks.First();
			_callbacks.Remove(next.Key);
			Phase = next.Key;
			next.Value(sender, this);
		}
	}
}

/// <summary>CanDragItems and CanReorderItems (stored), DragItemsStarting (never raised) and ContainerContentChanging.</summary>
public partial class ListViewBase
{
	TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs>? _containerContentChanging;

	public static DependencyProperty CanDragItemsProperty { get; } = DependencyProperty.Register(
		nameof(CanDragItems), typeof(bool), typeof(ListViewBase), new PropertyMetadata(false));

	public static DependencyProperty CanReorderItemsProperty { get; } = DependencyProperty.Register(
		nameof(CanReorderItems), typeof(bool), typeof(ListViewBase), new PropertyMetadata(false));

	/// <summary>Stored: items cannot be dragged out of the list in the layer.</summary>
	public bool CanDragItems
	{
		get => (bool)GetValue(CanDragItemsProperty);
		set => SetValue(CanDragItemsProperty, value);
	}

	/// <summary>Stored: items cannot be reordered by dragging in the layer.</summary>
	public bool CanReorderItems
	{
		get => (bool)GetValue(CanReorderItemsProperty);
		set => SetValue(CanReorderItemsProperty, value);
	}

	public event DragItemsStartingEventHandler DragItemsStarting
	{
		add { }
		remove { }
	}

	public event TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs> ContainerContentChanging
	{
		add => _containerContentChanging += value;
		remove => _containerContentChanging -= value;
	}

	void RaiseContainerContentChanging(DependencyObject container, object item, int index, bool recycled)
	{
		if (_containerContentChanging == null || container is not SelectorItem selectorItem)
			return;
		var args = new ContainerContentChangingEventArgs
		{
			Item = item, ItemContainer = selectorItem, ItemIndex = index, InRecycleQueue = recycled,
		};
		_containerContentChanging(this, args);
		if (!recycled)
			args.RunCallbacks(this);
	}
}
