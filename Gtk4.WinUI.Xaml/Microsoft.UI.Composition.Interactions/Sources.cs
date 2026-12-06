using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Composition.Interactions;

/// <summary>How a source treats the inputs of one kind (the pointer wheel) per axis.</summary>
public sealed class InteractionSourceConfiguration : CompositionObject
{
	internal InteractionSourceConfiguration(Compositor compositor) : base(compositor)
	{
	}

	public InteractionSourceRedirectionMode PositionXSourceMode { get; set; } = InteractionSourceRedirectionMode.Enabled;

	public InteractionSourceRedirectionMode PositionYSourceMode { get; set; } = InteractionSourceRedirectionMode.Enabled;

	public InteractionSourceRedirectionMode ScaleSourceMode { get; set; } = InteractionSourceRedirectionMode.Enabled;
}

/// <summary>The sources an <see cref="InteractionTracker"/> takes input from.</summary>
public sealed class CompositionInteractionSourceCollection : CompositionObject,
	IEnumerable<ICompositionInteractionSource>
{
	readonly List<ICompositionInteractionSource> _items = new List<ICompositionInteractionSource>();
	readonly InteractionTracker _tracker;

	internal CompositionInteractionSourceCollection(Compositor compositor, InteractionTracker tracker)
		: base(compositor)
	{
		_tracker = tracker;
	}

	public int Count => _items.Count;

	public void Add(ICompositionInteractionSource value)
	{
		if (value == null)
			throw new global::System.ArgumentNullException(nameof(value));
		if (_items.Contains(value))
			return;
		_items.Add(value);
		(value as VisualInteractionSource)?.Attach(_tracker);
	}

	public void Remove(ICompositionInteractionSource value)
	{
		if (value != null && _items.Remove(value))
			(value as VisualInteractionSource)?.Detach(_tracker);
	}

	public void RemoveAll()
	{
		foreach (var item in _items.ToArray())
			Remove(item);
	}

	public IEnumerator<ICompositionInteractionSource> GetEnumerator() => ((IEnumerable<ICompositionInteractionSource>)_items.ToArray()).GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
