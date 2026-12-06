using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml;
using global::Windows.Foundation;

namespace Microsoft.UI.Input.DragDrop;

/// <summary>
/// The drop side of an island: a drag started with <see cref="DragOperation"/> over the window of the island asks the
/// innermost island under the pointer that has a manager for its target (<see cref="TargetRequested"/>) and drives that
/// target. The pointer is the mouse over the window; the layer has no operating system drag, so a drag from or to
/// another program does not reach this type. <see cref="AreConcurrentOperationsEnabled"/> is kept and read back: the
/// layer runs one operation per window at a time and starting a second one throws.
/// </summary>
public sealed class DragDropManager : IDisposable
{
	static readonly ConditionalWeakTable<ContentIsland, DragDropManager> _managers =
		new ConditionalWeakTable<ContentIsland, DragDropManager>();

	static readonly List<WeakReference<DragDropManager>> All = new List<WeakReference<DragDropManager>>();

	readonly ContentIsland _island;
	bool _disposed;
	TypedEventHandler<DragDropManager, DropOperationTargetRequestedEventArgs>? _targetRequested;

	DragDropManager(ContentIsland island)
	{
		_island = island;
		lock (All)
		{
			All.RemoveAll(w => !w.TryGetTarget(out _));
			All.Add(new WeakReference<DragDropManager>(this));
		}
	}

	/// <summary>The manager of <paramref name="content"/>; one per island, until it is disposed.</summary>
	public static DragDropManager GetForIsland(ContentIsland content)
	{
		if (content == null)
			throw new ArgumentNullException(nameof(content));
		if (content.IsClosed)
			throw new InvalidOperationException("The island is closed.");
		if (_managers.TryGetValue(content, out var existing) && !existing._disposed)
			return existing;
		_managers.Remove(content);
		var manager = new DragDropManager(content);
		_managers.Add(content, manager);
		return manager;
	}

	public bool AreConcurrentOperationsEnabled { get; set; }

	public event TypedEventHandler<DragDropManager, DropOperationTargetRequestedEventArgs> TargetRequested
	{
		add => _targetRequested += value;
		remove => _targetRequested -= value;
	}

	internal ContentIsland Island => _island;

	internal bool IsDisposed => _disposed;

	public void Dispose()
	{
		_disposed = true;
		_managers.Remove(_island);
	}

	internal IDropOperationTarget? RequestTarget()
	{
		var handlers = _targetRequested;
		if (handlers == null)
			return null;
		var args = new DropOperationTargetRequestedEventArgs();
		handlers(this, args);
		return args.Target;
	}

	/// <summary>The managers of the islands shown in <paramref name="window"/>.</summary>
	internal static List<DragDropManager> OfWindow(Window window)
	{
		lock (All)
			return All.Select(w => w.TryGetTarget(out var m) ? m : null)
				.Where(m => m != null && !m._disposed && !m._island.IsClosed && ReferenceEquals(m._island.RootWindow, window))
				.ToList()!;
	}
}
