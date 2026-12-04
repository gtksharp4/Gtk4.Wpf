using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Describes the container a ListView or GridView is preparing. Every container is created when its item arrives (no
/// virtualisation), so <see cref="ListViewBase.ContainerContentChanging"/> is raised once per container with phase 0
/// and <see cref="InRecycleQueue"/> false. Callbacks registered with <see cref="RegisterUpdateCallback(TypedEventHandler{ListViewBase, ContainerContentChangingEventArgs})"/>
/// run right after the event, in phase order, instead of later on idle time.
/// </summary>
public sealed class ContainerContentChangingEventArgs
{
	readonly List<(uint Phase, TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs> Callback)> _callbacks =
		new List<(uint, TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs>)>();

	public ContainerContentChangingEventArgs()
	{
	}

	public bool Handled { get; set; }

	public bool InRecycleQueue { get; internal set; }

	public object Item { get; internal set; } = null!;

	public SelectorItem ItemContainer { get; internal set; } = null!;

	public int ItemIndex { get; internal set; }

	public uint Phase { get; internal set; }

	/// <summary>Calls <paramref name="callback"/> for the next phase of this container.</summary>
	public void RegisterUpdateCallback(TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs> callback) =>
		RegisterUpdateCallback(Phase + 1, callback);

	public void RegisterUpdateCallback(
		uint callbackPhase, TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs> callback)
	{
		if (callback == null)
			throw new System.ArgumentNullException(nameof(callback));
		_callbacks.Add((callbackPhase, callback));
	}

	/// <summary>Runs the registered callbacks, lowest phase first, until none is left (bounded for safety).</summary>
	internal void RunCallbacks(ListViewBase sender)
	{
		for (int guard = 0; guard < 1000 && _callbacks.Count > 0; guard++)
		{
			var next = _callbacks.OrderBy(c => c.Phase).First();
			_callbacks.Remove(next);
			Phase = next.Phase;
			next.Callback(sender, this);
		}
	}
}

public partial class ListViewBase
{
	public event TypedEventHandler<ListViewBase, ContainerContentChangingEventArgs>? ContainerContentChanging;

	internal void RaiseContainerContentChanging(DependencyObject container, object item, int index)
	{
		if (ContainerContentChanging == null || container is not SelectorItem selectorItem)
			return;
		var args = new ContainerContentChangingEventArgs
		{
			Item = item, ItemContainer = selectorItem, ItemIndex = index, Phase = 0, InRecycleQueue = false,
		};
		ContainerContentChanging(this, args);
		args.RunCallbacks(this);
	}
}
