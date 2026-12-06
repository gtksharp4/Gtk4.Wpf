using System;
using System.Runtime.CompilerServices;

namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// Tells the owner of a geometry tree about edits (a segment edit reaches the figure, the geometry and the path that
/// draws it). The public types carry no extra interface, so the subscriptions live in a side table.
/// </summary>
static class ChangeRelay
{
	sealed class Hub
	{
		public Action? Changed;
		public Action? Notify;
	}

	static readonly ConditionalWeakTable<object, Hub> _hubs = new ConditionalWeakTable<object, Hub>();

	static bool IsSource(object? o) => o is Geometry or PathFigure or PathSegment or PathFigureCollection
		or PathSegmentCollection or GeometryCollection or BrushCollection;

	/// <summary>A delegate that raises the change of <paramref name="owner"/>; a parent subscribes it to a child.</summary>
	public static Action Notifier(object owner)
	{
		var hub = _hubs.GetOrCreateValue(owner);
		return hub.Notify ??= () => hub.Changed?.Invoke();
	}

	/// <summary>Raises the change of <paramref name="owner"/>.</summary>
	public static void Raise(object owner)
	{
		if (_hubs.TryGetValue(owner, out var hub))
			hub.Changed?.Invoke();
	}

	/// <summary><paramref name="handler"/> runs when <paramref name="source"/> or anything below it changed.</summary>
	public static void Watch(object source, Action handler) => _hubs.GetOrCreateValue(source).Changed += handler;

	public static void Unwatch(object source, Action handler)
	{
		if (_hubs.TryGetValue(source, out var hub))
			hub.Changed -= handler;
	}

	public static void Attach(object? child, object parent)
	{
		if (IsSource(child))
			Watch(child!, Notifier(parent));
	}

	public static void Detach(object? child, object parent)
	{
		if (IsSource(child))
			Unwatch(child!, Notifier(parent));
	}

	/// <summary>Moves the subscription of <paramref name="parent"/> from the old to the new child.</summary>
	public static void Rehook(object parent, object? oldChild, object? newChild)
	{
		Detach(oldChild, parent);
		Attach(newChild, parent);
	}
}
