using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

[Flags]
public enum ElementRealizationOptions
{
	None = 0,
	ForceCreate = 1,
	SuppressAutoRecycle = 2,
}

public enum IndexBasedLayoutOrientation
{
	None = 0,
	TopToBottom = 1,
	LeftToRight = 2,
}

/// <summary>
/// The base of the layouts an ItemsRepeater uses. A layout measures and arranges the elements its context offers
/// (<see cref="VirtualizingLayoutContext"/> or <see cref="NonVirtualizingLayoutContext"/>); derive from
/// <see cref="VirtualizingLayout"/> or <see cref="NonVirtualizingLayout"/>.
/// </summary>
public class Layout : DependencyObject
{
	internal Layout()
	{
	}

	public IndexBasedLayoutOrientation IndexBasedLayoutOrientation { get; private set; }

	public event TypedEventHandler<Layout, object>? MeasureInvalidated;

	public event TypedEventHandler<Layout, object>? ArrangeInvalidated;

	public void InitializeForContext(LayoutContext context) => InitializeCore(context);

	public void UninitializeForContext(LayoutContext context) => UninitializeCore(context);

	public Size Measure(LayoutContext context, Size availableSize) => MeasureCore(context, availableSize);

	public Size Arrange(LayoutContext context, Size finalSize) => ArrangeCore(context, finalSize);

	protected void InvalidateMeasure() => MeasureInvalidated?.Invoke(this, null!);

	protected void InvalidateArrange() => ArrangeInvalidated?.Invoke(this, null!);

	protected void SetIndexBasedLayoutOrientation(IndexBasedLayoutOrientation orientation) =>
		IndexBasedLayoutOrientation = orientation;

	internal virtual void InitializeCore(LayoutContext context)
	{
	}

	internal virtual void UninitializeCore(LayoutContext context)
	{
	}

	internal virtual Size MeasureCore(LayoutContext context, Size availableSize) => default;

	internal virtual Size ArrangeCore(LayoutContext context, Size finalSize) => finalSize;

	/// <summary>The items behind a virtualizing context changed (before the repeater lays out again).</summary>
	internal virtual void ItemsChanged(LayoutContext context, object source, NotifyCollectionChangedEventArgs args)
	{
	}
}

public class LayoutContext : DependencyObject
{
	internal LayoutContext()
	{
	}

	/// <summary>State the layout keeps between its measure and arrange passes.</summary>
	public object LayoutState
	{
		get => LayoutStateCore;
		set => LayoutStateCore = value;
	}

	protected virtual object LayoutStateCore
	{
		get => _state!;
		set => _state = value;
	}

	object? _state;
}

/// <summary>
/// The context of a virtualizing layout: an index-based view of the items. This implementation realises every item
/// (there is no virtualisation), so <see cref="RealizationRect"/> and <see cref="VisibleRect"/> are unbounded and
/// <see cref="RecycleElement"/> does nothing.
/// </summary>
public class VirtualizingLayoutContext : LayoutContext
{
	public VirtualizingLayoutContext()
	{
	}

	public int ItemCount => ItemCountCore();

	public Point LayoutOrigin
	{
		get => LayoutOriginCore;
		set => LayoutOriginCore = value;
	}

	public Rect RealizationRect => RealizationRectCore();

	public int RecommendedAnchorIndex => RecommendedAnchorIndexCore;

#if !GTK4_UWP_WINUI2
	public Rect VisibleRect => VisibleRectCore();
#endif

	public object GetItemAt(int index) => GetItemAtCore(index);

	public UIElement GetOrCreateElementAt(int index) => GetOrCreateElementAtCore(index, ElementRealizationOptions.None);

	public UIElement GetOrCreateElementAt(int index, ElementRealizationOptions options) =>
		GetOrCreateElementAtCore(index, options);

	public void RecycleElement(UIElement element) => RecycleElementCore(element);

	protected virtual int ItemCountCore() => 0;

	protected virtual object GetItemAtCore(int index) => throw new ArgumentOutOfRangeException(nameof(index));

	protected virtual Rect RealizationRectCore() => new Rect(0, 0, double.PositiveInfinity, double.PositiveInfinity);

	protected virtual UIElement GetOrCreateElementAtCore(int index, ElementRealizationOptions options) =>
		throw new ArgumentOutOfRangeException(nameof(index));

	protected virtual void RecycleElementCore(UIElement element)
	{
	}

#if !GTK4_UWP_WINUI2
	protected virtual Rect VisibleRectCore() => new Rect(0, 0, double.PositiveInfinity, double.PositiveInfinity);
#endif

	protected virtual Point LayoutOriginCore { get; set; }

	protected virtual int RecommendedAnchorIndexCore => -1;
}

/// <summary>The context of a non-virtualizing layout: every element of the repeater, in item order.</summary>
public class NonVirtualizingLayoutContext : LayoutContext
{
	public NonVirtualizingLayoutContext()
	{
	}

	public IReadOnlyList<UIElement> Children => ChildrenCore;

	protected virtual IReadOnlyList<UIElement> ChildrenCore => Array.Empty<UIElement>();
}

/// <summary>Derive to write a layout over the item-index API of <see cref="VirtualizingLayoutContext"/>.</summary>
public class VirtualizingLayout : Layout
{
	public VirtualizingLayout()
	{
	}

	protected virtual void InitializeForContextCore(VirtualizingLayoutContext context)
	{
	}

	protected virtual void UninitializeForContextCore(VirtualizingLayoutContext context)
	{
	}

	protected virtual Size MeasureOverride(VirtualizingLayoutContext context, Size availableSize) => default;

	protected virtual Size ArrangeOverride(VirtualizingLayoutContext context, Size finalSize) => default;

	protected virtual void OnItemsChangedCore(
		VirtualizingLayoutContext context, object source, NotifyCollectionChangedEventArgs args)
	{
	}

	static VirtualizingLayoutContext Cast(LayoutContext context) =>
		context as VirtualizingLayoutContext
			?? throw new ArgumentException("A virtualizing layout needs a VirtualizingLayoutContext.", nameof(context));

	internal override void InitializeCore(LayoutContext context) => InitializeForContextCore(Cast(context));

	internal override void UninitializeCore(LayoutContext context) => UninitializeForContextCore(Cast(context));

	internal override Size MeasureCore(LayoutContext context, Size availableSize) =>
		MeasureOverride(Cast(context), availableSize);

	internal override Size ArrangeCore(LayoutContext context, Size finalSize) =>
		ArrangeOverride(Cast(context), finalSize);

	internal override void ItemsChanged(LayoutContext context, object source, NotifyCollectionChangedEventArgs args) =>
		OnItemsChangedCore(Cast(context), source, args);
}

/// <summary>Derive to write a layout over the plain children list of <see cref="NonVirtualizingLayoutContext"/>.</summary>
public class NonVirtualizingLayout : Layout
{
	public NonVirtualizingLayout()
	{
	}

	protected virtual void InitializeForContextCore(NonVirtualizingLayoutContext context)
	{
	}

	protected virtual void UninitializeForContextCore(NonVirtualizingLayoutContext context)
	{
	}

	protected virtual Size MeasureOverride(NonVirtualizingLayoutContext context, Size availableSize) => default;

	protected virtual Size ArrangeOverride(NonVirtualizingLayoutContext context, Size finalSize) => default;

	static NonVirtualizingLayoutContext Cast(LayoutContext context) =>
		context as NonVirtualizingLayoutContext
			?? throw new ArgumentException(
				"A non-virtualizing layout needs a NonVirtualizingLayoutContext.", nameof(context));

	internal override void InitializeCore(LayoutContext context) => InitializeForContextCore(Cast(context));

	internal override void UninitializeCore(LayoutContext context) => UninitializeForContextCore(Cast(context));

	internal override Size MeasureCore(LayoutContext context, Size availableSize) =>
		MeasureOverride(Cast(context), availableSize);

	internal override Size ArrangeCore(LayoutContext context, Size finalSize) =>
		ArrangeOverride(Cast(context), finalSize);
}
