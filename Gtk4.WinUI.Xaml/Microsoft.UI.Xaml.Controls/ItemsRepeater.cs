using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

public sealed class ItemsRepeaterElementPreparedEventArgs
{
	internal ItemsRepeaterElementPreparedEventArgs(UIElement element, int index)
	{
		Element = element;
		Index = index;
	}

	public UIElement Element { get; }

	public int Index { get; }
}

public sealed class ItemsRepeaterElementClearingEventArgs
{
	internal ItemsRepeaterElementClearingEventArgs(UIElement element)
	{
		Element = element;
	}

	public UIElement Element { get; }
}

public sealed class ItemsRepeaterElementIndexChangedEventArgs
{
	internal ItemsRepeaterElementIndexChangedEventArgs(UIElement element, int oldIndex, int newIndex)
	{
		Element = element;
		OldIndex = oldIndex;
		NewIndex = newIndex;
	}

	public UIElement Element { get; }

	public int NewIndex { get; }

	public int OldIndex { get; }
}

/// <summary>
/// Shows a data collection through a <see cref="Layout"/>. The <see cref="ItemTemplate"/> (an element factory such as a
/// DataTemplate or DataTemplateSelector) builds one element per item; without a template an element item is shown as
/// it is and any other item as its text. There is no virtualisation and no recycle pool: every element is realised
/// when the items arrive and cleared (<see cref="ElementClearing"/>) when its item leaves. The cache lengths are stored
/// only. Without a scroll host the layouts see an unbounded realisation rectangle.
/// </summary>
public partial class ItemsRepeater : FrameworkElement
{
	readonly List<UIElement> _elements = new List<UIElement>();
	readonly IReadOnlyList<UIElement> _readOnly;
	ItemsSourceView? _view;
	bool _ownsView;
	LayoutContext? _context;
	object? _builtWith;

	public ItemsRepeater()
	{
		_readOnly = _elements.AsReadOnly();
		var host = (HostedPanel)Peer;
		host.Measurer = MeasureLayout;
		host.Arranger = ArrangeLayout;
		host.MinimumIsNaturalVertical = true;
		SetValue(LayoutProperty, new StackLayout());
	}

	public static DependencyProperty BackgroundProperty { get; } = DependencyProperty.Register(
		nameof(Background), typeof(Brush), typeof(ItemsRepeater), new PropertyMetadata(null!));

	public static DependencyProperty HorizontalCacheLengthProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalCacheLength), typeof(double), typeof(ItemsRepeater), new PropertyMetadata(2.0));

	public static DependencyProperty ItemTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ItemTemplate), typeof(object), typeof(ItemsRepeater), new PropertyMetadata(null!, OnTemplateChanged));

	public static DependencyProperty ItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(ItemsSource), typeof(object), typeof(ItemsRepeater), new PropertyMetadata(null!, OnItemsSourceChanged));

	public static DependencyProperty LayoutProperty { get; } = DependencyProperty.Register(
		nameof(Layout), typeof(Layout), typeof(ItemsRepeater), new PropertyMetadata(null!, OnLayoutChanged));

	public static DependencyProperty VerticalCacheLengthProperty { get; } = DependencyProperty.Register(
		nameof(VerticalCacheLength), typeof(double), typeof(ItemsRepeater), new PropertyMetadata(2.0));

	public Brush Background
	{
		get => (Brush)GetValue(BackgroundProperty);
		set => SetValue(BackgroundProperty, value);
	}

	public double HorizontalCacheLength
	{
		get => (double)GetValue(HorizontalCacheLengthProperty);
		set => SetValue(HorizontalCacheLengthProperty, value);
	}

	/// <summary>An <see cref="IElementFactory"/>: a DataTemplate, a DataTemplateSelector or a custom factory.</summary>
	public object ItemTemplate
	{
		get => GetValue(ItemTemplateProperty);
		set => SetValue(ItemTemplateProperty, value);
	}

	public object ItemsSource
	{
		get => GetValue(ItemsSourceProperty);
		set => SetValue(ItemsSourceProperty, value);
	}

	public ItemsSourceView ItemsSourceView => _view!;

	public Layout Layout
	{
		get => (Layout)GetValue(LayoutProperty);
		set => SetValue(LayoutProperty, value);
	}

	public double VerticalCacheLength
	{
		get => (double)GetValue(VerticalCacheLengthProperty);
		set => SetValue(VerticalCacheLengthProperty, value);
	}

	public event TypedEventHandler<ItemsRepeater, ItemsRepeaterElementClearingEventArgs>? ElementClearing;

	public event TypedEventHandler<ItemsRepeater, ItemsRepeaterElementIndexChangedEventArgs>? ElementIndexChanged;

	public event TypedEventHandler<ItemsRepeater, ItemsRepeaterElementPreparedEventArgs>? ElementPrepared;

	/// <summary>The index of the item shown by <paramref name="element"/>, or -1 for an element that is not one.</summary>
	public int GetElementIndex(UIElement element) => _elements.IndexOf(element ?? throw new ArgumentNullException(nameof(element)));

	/// <summary>The element of the item at <paramref name="index"/>; every item is realised, so only a bad index gives null.</summary>
	public UIElement TryGetElement(int index) => index >= 0 && index < _elements.Count ? _elements[index] : null!;

	public UIElement GetOrCreateElement(int index)
	{
		if (index < 0 || index >= _elements.Count)
			throw new ArgumentOutOfRangeException(nameof(index));
		return _elements[index];
	}

	internal override Wpf.FrameworkElement CreatePeer() => new HostedPanel();

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren => _elements;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == BackgroundProperty)
			((HostedPanel)Peer).Background = ((Brush?)value).ToWpf();
	}

	static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((ItemsRepeater)d).SetSource(e.NewValue);

	static void OnTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((ItemsRepeater)d).Rebuild();

	static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((ItemsRepeater)d).SetLayout((Layout?)e.OldValue, (Layout?)e.NewValue);

	void SetSource(object? source)
	{
		if (_view != null)
		{
			_view.CollectionChanged -= OnCollectionChanged;
			if (_ownsView)
				_view.Detach();
		}
		var supplied = source as ItemsSourceView;
		_ownsView = source != null && supplied == null;
		_view = source == null ? null : supplied ?? new ItemsSourceView(source);
		if (_view != null)
			_view.CollectionChanged += OnCollectionChanged;
		Rebuild();
	}

	void SetLayout(Layout? old, Layout? layout)
	{
		if (old != null)
		{
			old.MeasureInvalidated -= OnLayoutInvalidated;
			old.ArrangeInvalidated -= OnLayoutInvalidated;
			if (_context != null)
				old.UninitializeForContext(_context);
		}
		_context = layout == null ? null
			: layout is NonVirtualizingLayout ? new NonVirtualizingContext(this) : new VirtualizingContext(this);
		if (layout != null)
		{
			layout.MeasureInvalidated += OnLayoutInvalidated;
			layout.ArrangeInvalidated += OnLayoutInvalidated;
			layout.InitializeForContext(_context!);
		}
		Invalidate();
	}

	void OnLayoutInvalidated(Layout sender, object args) => Invalidate();

	void Invalidate() => ((HostedPanel)Peer).InvalidateHost();

	UIElement CreateElement(int index)
	{
		object item = _view!.GetAt(index);
		var element = ItemTemplate is IElementFactory factory
			? factory.GetElement(new ElementFactoryGetArgs { Data = item, Parent = this })
			: item as UIElement ?? ItemElements.FromTemplate(null, item);
		return element ?? throw new InvalidOperationException("The element factory returned no element.");
	}

	void Attach(int index, UIElement element)
	{
		_elements.Insert(index, element);
		((Wpf.Controls.Panel)Peer).Children.Insert(index, element.Peer);
		(element as FrameworkElement)?.SetParentCore(this);
	}

	UIElement Detach(int index)
	{
		var element = _elements[index];
		ElementClearing?.Invoke(this, new ItemsRepeaterElementClearingEventArgs(element));
		_elements.RemoveAt(index);
		NoteRemoved(element);
		((Wpf.Controls.Panel)Peer).Children.Remove(element.Peer);
		(element as FrameworkElement)?.SetParentCore(null);
		if (_builtWith is IElementFactory factory)
			factory.RecycleElement(new ElementFactoryRecycleArgs { Element = element, Parent = this });
		return element;
	}

	void Realize(int index)
	{
		var element = CreateElement(index);
		Attach(index, element);
		ElementPrepared?.Invoke(this, new ItemsRepeaterElementPreparedEventArgs(element, index));
		NoteAdded(element);
	}

	void Rebuild()
	{
		while (_elements.Count > 0)
			Detach(_elements.Count - 1);
		_builtWith = ItemTemplate;
		for (int i = 0; i < (_view?.Count ?? 0); i++)
			Realize(i);
		Invalidate();
	}

	void ShiftFrom(int start, int delta)
	{
		for (int i = start; i < _elements.Count; i++)
			ElementIndexChanged?.Invoke(this, new ItemsRepeaterElementIndexChangedEventArgs(_elements[i], i - delta, i));
	}

	void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		_trackingChange = e.Action;
		switch (e.Action)
		{
			case NotifyCollectionChangedAction.Add:
			{
				int at = e.NewStartingIndex < 0 ? _elements.Count : e.NewStartingIndex;
				int count = e.NewItems?.Count ?? 1;
				for (int i = 0; i < count; i++)
					Realize(at + i);
				ShiftFrom(at + count, count);
				break;
			}
			case NotifyCollectionChangedAction.Remove:
			{
				int at = e.OldStartingIndex < 0 ? _elements.Count - 1 : e.OldStartingIndex;
				int count = e.OldItems?.Count ?? 1;
				for (int i = 0; i < count; i++)
					Detach(at);
				ShiftFrom(at, -count);
				break;
			}
			case NotifyCollectionChangedAction.Replace:
			{
				int at = e.NewStartingIndex < 0 ? e.OldStartingIndex : e.NewStartingIndex;
				int count = e.NewItems?.Count ?? 1;
				for (int i = 0; i < count; i++)
				{
					Detach(at + i);
					Realize(at + i);
				}
				break;
			}
			case NotifyCollectionChangedAction.Move:
			{
				int from = e.OldStartingIndex, to = e.NewStartingIndex;
				var moved = _elements[from];
				_elements.RemoveAt(from);
				_elements.Insert(to, moved);
				var children = ((Wpf.Controls.Panel)Peer).Children;
				children.Remove(moved.Peer);
				children.Insert(to, moved.Peer);
				for (int i = Math.Min(from, to); i <= Math.Max(from, to); i++)
				{
					int old = i == to ? from : from < to ? i + 1 : i - 1;
					ElementIndexChanged?.Invoke(this, new ItemsRepeaterElementIndexChangedEventArgs(_elements[i], old, i));
				}
				break;
			}
			default:
				Rebuild();
				break;
		}
		if (_context != null)
			Layout?.ItemsChanged(_context, sender!, e);
		_trackingChange = null;
		Invalidate();
	}

	Wpf.Size MeasureLayout(Wpf.Size available)
	{
		if (Layout == null || _context == null)
			return default;
		var size = Layout.Measure(_context, new Size(available.Width, available.Height));
		return new Wpf.Size(size.Width, size.Height);
	}

	Wpf.Size ArrangeLayout(Wpf.Size final)
	{
		if (Layout != null && _context != null)
			Layout.Arrange(_context, new Size(final.Width, final.Height));
		AfterArrange();
		return final;
	}

	sealed class VirtualizingContext : VirtualizingLayoutContext
	{
		readonly ItemsRepeater _owner;

		public VirtualizingContext(ItemsRepeater owner)
		{
			_owner = owner;
		}

		protected override int ItemCountCore() => _owner._view?.Count ?? 0;

		protected override object GetItemAtCore(int index) => _owner._view!.GetAt(index);

		protected override UIElement GetOrCreateElementAtCore(int index, ElementRealizationOptions options) =>
			_owner.GetOrCreateElement(index);
	}

	sealed class NonVirtualizingContext : NonVirtualizingLayoutContext
	{
		readonly ItemsRepeater _owner;

		public NonVirtualizingContext(ItemsRepeater owner)
		{
			_owner = owner;
		}

		protected override IReadOnlyList<UIElement> ChildrenCore => _owner._readOnly;
	}
}
