using System;
using System.Collections;
using System.Collections.Generic;
using global::Windows.Foundation;

namespace Microsoft.UI.Composition;

/// <summary>
/// The batch of the animations started before the compositor's next commit, which here is the next tick of the
/// animation clock (about 16 ms, or the next manual advance). It ends at that tick, and <see cref="Completed"/> is
/// raised once the batch has ended and every animation of its types started in it has ended.
/// </summary>
public sealed class CompositionCommitBatch : CompositionObject
{
	readonly CompositionScopedBatch _batch;

	internal CompositionCommitBatch(Compositor compositor, CompositionBatchTypes types) : base(compositor)
	{
		_batch = compositor.CreateScopedBatch(types);
		_batch.Completed += (s, e) => Completed?.Invoke(this, e);
		CompositionClock.QueueCommit(() => _batch.End());
	}

	internal CompositionBatchTypes Types => _batch.Types;

	public bool IsActive => _batch.IsActive;

	public bool IsEnded => _batch.IsEnded;

	public event TypedEventHandler<object, CompositionBatchCompletedEventArgs>? Completed;
}

public sealed partial class Compositor
{
	CompositionCommitBatch? _commitBatch;

	/// <summary>
	/// The batch for the animations started in the current frame. Calls before the next commit return the same batch
	/// while its types match, and a new batch when they differ.
	/// </summary>
	public CompositionCommitBatch GetCommitBatch(CompositionBatchTypes batchType)
	{
		if (_commitBatch == null || _commitBatch.IsEnded || _commitBatch.Types != batchType)
			_commitBatch = new CompositionCommitBatch(this, batchType);
		return _commitBatch;
	}
}

static partial class CompositionClock
{
	static readonly List<Action> _commits = new List<Action>();

	static bool HasCommits => _commits.Count > 0;

	/// <summary>Runs <paramref name="commit"/> at the next tick of the clock, before the animations move.</summary>
	public static void QueueCommit(Action commit)
	{
		_commits.Add(commit);
		EnsureTimer();
	}

	static void RunCommits()
	{
		if (_commits.Count == 0)
			return;
		var commits = _commits.ToArray();
		_commits.Clear();
		foreach (var commit in commits)
			commit();
	}
}

/// <summary>
/// What the composition layer can do on GTK: nothing that needs the GPU compositor. <see cref="AreEffectsSupported"/>
/// and <see cref="AreEffectsFast"/> are false because effect graphs (CompositionEffectBrush, backdrop and blur
/// brushes) are not implemented; the capabilities never change, so <see cref="Changed"/> is never raised.
/// </summary>
public sealed class CompositionCapabilities
{
	public CompositionCapabilities()
	{
	}

	public event TypedEventHandler<CompositionCapabilities, object>? Changed
	{
		add { }
		remove { }
	}

	public bool AreEffectsFast() => false;

	public bool AreEffectsSupported() => false;
}

/// <summary>
/// The Visuals added with <see cref="Add"/>, in no particular order; a visual is in the collection once. The members
/// are those of the real collection, which composition lights and projected shadows hand out.
/// </summary>
public sealed class VisualUnorderedCollection : CompositionObject, IEnumerable<Visual>
{
	readonly List<Visual> _items = new List<Visual>();

	internal VisualUnorderedCollection(Compositor compositor) : base(compositor)
	{
	}

	public int Count => _items.Count;

	public void Add(Visual newVisual)
	{
		if (newVisual == null)
			throw new ArgumentNullException(nameof(newVisual));
		if (_items.Contains(newVisual))
			return;
		_items.Add(newVisual);
		newVisual.AddRenderParent(this);
		Invalidate();
	}

	public void Remove(Visual visual)
	{
		if (visual == null || !_items.Remove(visual))
			return;
		visual.RemoveRenderParent(this);
		Invalidate();
	}

	public void RemoveAll()
	{
		foreach (var visual in _items)
			visual.RemoveRenderParent(this);
		_items.Clear();
		Invalidate();
	}

	public IEnumerator<Visual> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
