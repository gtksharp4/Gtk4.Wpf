using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public enum AnnotatedScrollBarScrollingEventKind
{
	Click = 0,
	Drag = 1,
	IncrementButton = 2,
	DecrementButton = 3,
}

/// <summary>A label along the track of an <see cref="AnnotatedScrollBar"/>, at an offset of the scrolled content.</summary>
public sealed class AnnotatedScrollBarLabel
{
	public AnnotatedScrollBarLabel(object content, double scrollOffset)
	{
		Content = content;
		ScrollOffset = scrollOffset;
	}

	public object Content { get; }

	public double ScrollOffset { get; }
}

/// <summary>Raised for the label shown beside the thumb; a handler may replace <see cref="Content"/>.</summary>
public sealed class AnnotatedScrollBarDetailLabelRequestedEventArgs
{
	internal AnnotatedScrollBarDetailLabelRequestedEventArgs(object content, double scrollOffset)
	{
		Content = content;
		ScrollOffset = scrollOffset;
	}

	public object Content { get; set; }

	public double ScrollOffset { get; }
}

/// <summary>Raised before a user action scrolls the target; <see cref="Cancel"/> keeps the target where it is.</summary>
public sealed class AnnotatedScrollBarScrollingEventArgs
{
	internal AnnotatedScrollBarScrollingEventArgs(AnnotatedScrollBarScrollingEventKind kind, double scrollOffset)
	{
		ScrollingEventKind = kind;
		ScrollOffset = scrollOffset;
	}

	public bool Cancel { get; set; }

	public AnnotatedScrollBarScrollingEventKind ScrollingEventKind { get; }

	public double ScrollOffset { get; }
}

/// <summary>
/// A vertical scroll bar with labels along its track, scrolled by a <see cref="ScrollPresenter"/> through
/// <see cref="ScrollController"/> (set it as the presenter's VerticalScrollController, or the ItemsView's). The thumb
/// follows the offset the presenter reports; dragging it, clicking a label and the two buttons (which step by
/// <see cref="SmallChange"/>) ask the presenter to scroll, after <see cref="Scrolling"/>. While the pointer is over
/// the bar a detail label shows the label at or before the thumb, through <see cref="DetailLabelRequested"/>. The
/// labels are laid out by their offsets in the scrolled range; the bar is built from a Slider and two Buttons, so it
/// is not templated (no ControlTemplate parts) and the thumb moves in the engine's slider.
/// </summary>
public class AnnotatedScrollBar : Control
{
	readonly Grid _root = new Grid();
	readonly Button _decrement = new Button { Content = "\u25B4", Padding = new Thickness(2) };
	readonly Button _increment = new Button { Content = "\u25BE", Padding = new Thickness(2) };
	readonly Slider _track = new Slider { Orientation = Orientation.Vertical, IsDirectionReversed = true };
	readonly Grid _labelGrid = new Grid();
	readonly Grid _detailGrid = new Grid();
	readonly ContentPresenter _detail = new ContentPresenter();
	readonly BarController _controller;
	readonly List<UIElement> _labelElements = new();
	readonly List<AnnotatedScrollBarLabel> _shown = new();
	// The tap handler of each label element, and the elements the label template made (to give back on a rebuild).
	readonly Dictionary<UIElement, Microsoft.UI.Xaml.Input.TappedEventHandler> _tapHandlers = new();
	readonly List<UIElement> _templated = new();
	IList<AnnotatedScrollBarLabel> _labels = null!;
	TypedEventHandler<AnnotatedScrollBar, AnnotatedScrollBarDetailLabelRequestedEventArgs>? _detailLabelRequested;
	TypedEventHandler<AnnotatedScrollBar, AnnotatedScrollBarScrollingEventArgs>? _scrolling;
	double _min;
	double _max;
	double _offset;
	bool _scrollable;
	bool _updating;
	bool _hover;
	double _builtMin = double.NaN;
	double _builtMax = double.NaN;

	public AnnotatedScrollBar()
	{
		_controller = new BarController(this);
		SetLabels(NewLabels());
		HorizontalAlignment = HorizontalAlignment.Left;
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Place(_decrement, 0, 1);
		Place(_increment, 2, 1);
		Place(_detailGrid, 1, 0);
		Place(_track, 1, 1);
		Place(_labelGrid, 1, 2);
		_detailGrid.Visibility = Visibility.Collapsed;
		_detail.Margin = new Thickness(4, 0, 4, 0);
		_decrement.Click += (s, e) => Step(-1);
		_increment.Click += (s, e) => Step(1);
		_track.ValueChanged += OnTrackValueChanged;
		PointerEntered += (s, e) =>
		{
			_hover = true;
			UpdateDetail(_track.Value, false);
		};
		PointerExited += (s, e) =>
		{
			_hover = false;
			_detailGrid.Visibility = Visibility.Collapsed;
		};
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		ApplyRange();
	}

	public static DependencyProperty DetailLabelTemplateProperty { get; } = DependencyProperty.Register(
		nameof(DetailLabelTemplate), typeof(IElementFactory), typeof(AnnotatedScrollBar), new PropertyMetadata(null!));

	public static DependencyProperty LabelsProperty { get; } = DependencyProperty.Register(
		nameof(Labels), typeof(IList<AnnotatedScrollBarLabel>), typeof(AnnotatedScrollBar), new PropertyMetadata(null!));

	public static DependencyProperty LabelTemplateProperty { get; } = DependencyProperty.Register(
		nameof(LabelTemplate), typeof(IElementFactory), typeof(AnnotatedScrollBar), new PropertyMetadata(null!));

	public static DependencyProperty SmallChangeProperty { get; } = DependencyProperty.Register(
		nameof(SmallChange), typeof(double), typeof(AnnotatedScrollBar), new PropertyMetadata(1.0));

	/// <summary>Builds the element of the detail label from its content.</summary>
	public IElementFactory DetailLabelTemplate
	{
		get => (IElementFactory)GetValue(DetailLabelTemplateProperty);
		set => SetValue(DetailLabelTemplateProperty, value);
	}

	/// <summary>The labels along the track (an empty list at first); setting the list replaces them.</summary>
	public IList<AnnotatedScrollBarLabel> Labels
	{
		get => _labels;
		set
		{
			SetLabels(value ?? NewLabels());
			SetValue(LabelsProperty, _labels);
		}
	}

	/// <summary>Builds the element of each label from its content.</summary>
	public IElementFactory LabelTemplate
	{
		get => (IElementFactory)GetValue(LabelTemplateProperty);
		set => SetValue(LabelTemplateProperty, value);
	}

	/// <summary>The controller to give a ScrollPresenter, so that it and this bar scroll each other.</summary>
	public IScrollController ScrollController => _controller;

	/// <summary>The offset step of the two buttons.</summary>
	public double SmallChange
	{
		get => (double)GetValue(SmallChangeProperty);
		set => SetValue(SmallChangeProperty, value);
	}

	public event TypedEventHandler<AnnotatedScrollBar, AnnotatedScrollBarDetailLabelRequestedEventArgs>
		DetailLabelRequested
	{
		add => _detailLabelRequested += value;
		remove => _detailLabelRequested -= value;
	}

	public event TypedEventHandler<AnnotatedScrollBar, AnnotatedScrollBarScrollingEventArgs> Scrolling
	{
		add => _scrolling += value;
		remove => _scrolling -= value;
	}

	internal Slider Track => _track;

	internal Button DecrementButton => _decrement;

	internal Button IncrementButton => _increment;

	/// <summary>The elements of the labels, in offset order.</summary>
	internal IReadOnlyList<UIElement> LabelElements => _labelElements;

	/// <summary>The content the detail label shows, null when there is no label.</summary>
	internal object? DetailContent => _detail.Content;

	internal bool DetailVisible => _detailGrid.Visibility == Visibility.Visible;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == LabelsProperty && !ReferenceEquals(value, _labels))
			SetLabels((IList<AnnotatedScrollBarLabel>?)value ?? NewLabels());
		else if (dp == LabelTemplateProperty)
			BuildLabels();
		else if (dp == IsEnabledProperty)
			ApplyEnabled();
	}

	static void Place(FrameworkElement element, int row, int column)
	{
		Grid.SetRow(element, row);
		Grid.SetColumn(element, column);
	}

	static IList<AnnotatedScrollBarLabel> NewLabels() => new ObservableCollection<AnnotatedScrollBarLabel>();

	void SetLabels(IList<AnnotatedScrollBarLabel> labels)
	{
		if (_labels is INotifyCollectionChanged old)
			old.CollectionChanged -= OnLabelsChanged;
		_labels = labels;
		if (labels is INotifyCollectionChanged notify)
			notify.CollectionChanged += OnLabelsChanged;
		BuildLabels();
	}

	void OnLabelsChanged(object? sender, NotifyCollectionChangedEventArgs e) => BuildLabels();

	// The rows of the label grid are weighted by the gaps between the offsets, so that a label sits at its fraction
	// of the track: a spacer up to the first label, then one row per label that lasts until the next.
	void BuildLabels()
	{
		foreach (var pair in _tapHandlers)
			pair.Key.Tapped -= pair.Value;
		_tapHandlers.Clear();
		var recycle = LabelTemplate;
		foreach (var made in _templated)
			recycle?.RecycleElement(new ElementFactoryRecycleArgs { Element = made, Parent = this });
		_templated.Clear();
		_labelGrid.Children.Clear();
		_labelGrid.RowDefinitions.Clear();
		_labelElements.Clear();
		_shown.Clear();
		_builtMin = _min;
		_builtMax = _max;
		_shown.AddRange(_labels.Where(l => l != null).OrderBy(l => l.ScrollOffset));
		if (_shown.Count == 0)
			return;
		double min = _min, range = Range();
		var fractions = _shown.Select(l => Math.Max(0, Math.Min(1, (l.ScrollOffset - min) / range))).ToList();
		_labelGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Weight(fractions[0]), GridUnitType.Star) });
		for (int i = 0; i < _shown.Count; i++)
		{
			double next = i + 1 < _shown.Count ? fractions[i + 1] : 1;
			_labelGrid.RowDefinitions.Add(new RowDefinition
			{
				Height = new GridLength(Weight(next - fractions[i]), GridUnitType.Star),
			});
			var element = LabelElement(_shown[i]);
			element.VerticalAlignment = VerticalAlignment.Top;
			element.Margin = new Thickness(4, 0, 4, 0);
			Grid.SetRow(element, i + 1);
			var label = _shown[i];
			Microsoft.UI.Xaml.Input.TappedEventHandler tapped = (s, e) => ClickLabel(label);
			element.Tapped += tapped;
			_tapHandlers[element] = tapped;
			_labelGrid.Children.Add(element);
			_labelElements.Add(element);
		}
	}

	static double Weight(double fraction) => Math.Max(fraction, 0.0001);

	// A range of zero is treated as 1 so that the fractions stay finite.
	double Range() => _max > _min ? _max - _min : 1;

	FrameworkElement LabelElement(AnnotatedScrollBarLabel label)
	{
		var template = LabelTemplate;
		if (template?.GetElement(new ElementFactoryGetArgs { Data = label.Content, Parent = this }) is FrameworkElement made)
		{
			_templated.Add(made);
			return made;
		}
		if (label.Content is FrameworkElement element)
			return element;
		return new TextBlock { Text = label.Content?.ToString() ?? string.Empty };
	}

	void ApplyEnabled()
	{
		bool enabled = IsEnabled && _scrollable;
		_track.IsEnabled = enabled;
		_decrement.IsEnabled = enabled;
		_increment.IsEnabled = enabled;
	}

	// Shows the values the presenter reported on the thumb, without treating them as a user action.
	void ApplyRange()
	{
		_updating = true;
		try
		{
			double max = Math.Max(_max, _min);
			if (max > _track.Maximum)
			{
				_track.Maximum = max;
				_track.Minimum = _min;
			}
			else
			{
				_track.Minimum = _min;
				_track.Maximum = max;
			}
			_track.Value = Math.Max(_min, Math.Min(max, _offset));
		}
		finally
		{
			_updating = false;
		}
		ApplyEnabled();
		if (_builtMin != _min || _builtMax != _max)
			BuildLabels();
		if (_hover)
			UpdateDetail(_offset, false);
	}

	void OnTrackValueChanged(object sender, Primitives.RangeBaseValueChangedEventArgs e)
	{
		if (!_updating)
			UserScroll(AnnotatedScrollBarScrollingEventKind.Drag, e.NewValue);
	}

	void Step(int direction)
	{
		if (!_scrollable || !IsEnabled)
			return;
		var kind = direction > 0
			? AnnotatedScrollBarScrollingEventKind.IncrementButton
			: AnnotatedScrollBarScrollingEventKind.DecrementButton;
		double target = Math.Max(_min, Math.Min(_max, _offset + direction * SmallChange));
		if (RaiseScrolling(kind, target))
			_controller.RaiseScrollBy(direction * SmallChange);
		else
			Restore();
	}

	/// <summary>A click on a label scrolls to its offset.</summary>
	internal void ClickLabel(AnnotatedScrollBarLabel label)
	{
		if (_scrollable && IsEnabled)
			UserScroll(AnnotatedScrollBarScrollingEventKind.Click, label.ScrollOffset);
	}

	void UserScroll(AnnotatedScrollBarScrollingEventKind kind, double offset)
	{
		offset = Math.Max(_min, Math.Min(Math.Max(_max, _min), offset));
		UpdateDetail(offset, true);
		if (RaiseScrolling(kind, offset))
			_controller.RaiseScrollTo(offset, kind == AnnotatedScrollBarScrollingEventKind.Drag
				? ScrollingAnimationMode.Disabled : ScrollingAnimationMode.Auto);
		else
			Restore();
	}

	bool RaiseScrolling(AnnotatedScrollBarScrollingEventKind kind, double offset)
	{
		var args = new AnnotatedScrollBarScrollingEventArgs(kind, offset);
		_scrolling?.Invoke(this, args);
		return !args.Cancel;
	}

	// A cancelled action puts the thumb back where the presenter has the view.
	void Restore()
	{
		_updating = true;
		try
		{
			_track.Value = _offset;
		}
		finally
		{
			_updating = false;
		}
		if (_hover)
			UpdateDetail(_offset, false);
	}

	void UpdateDetail(double offset, bool force)
	{
		if (_shown.Count == 0)
		{
			_detail.Content = null!;
			_detailGrid.Visibility = Visibility.Collapsed;
			return;
		}
		var label = _shown.LastOrDefault(l => l.ScrollOffset <= offset) ?? _shown[0];
		object content = label.Content;
		if (_detailLabelRequested != null)
		{
			var args = new AnnotatedScrollBarDetailLabelRequestedEventArgs(content, label.ScrollOffset);
			_detailLabelRequested.Invoke(this, args);
			content = args.Content;
		}
		var template = DetailLabelTemplate;
		_detail.Content = template?.GetElement(new ElementFactoryGetArgs { Data = content, Parent = this }) is { } made
			? made : content;
		// The detail sits beside the thumb: a spacer row above it weighted by the thumb's fraction.
		double fraction = Math.Max(0, Math.Min(1, (offset - _min) / Range()));
		_detailGrid.Children.Clear();
		_detailGrid.RowDefinitions.Clear();
		_detailGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Weight(fraction), GridUnitType.Star) });
		_detailGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Weight(1 - fraction), GridUnitType.Star) });
		Grid.SetRow(_detail, 1);
		_detail.VerticalAlignment = VerticalAlignment.Top;
		_detailGrid.Children.Add(_detail);
		if (_hover || force)
			_detailGrid.Visibility = Visibility.Visible;
	}

	/// <summary>The controller of the bar: the presenter feeds it the range and answers what it requests.</summary>
	sealed class BarController : IScrollController
	{
		readonly AnnotatedScrollBar _bar;
		TypedEventHandler<IScrollController, ScrollControllerAddScrollVelocityRequestedEventArgs>? _velocity;
		TypedEventHandler<IScrollController, ScrollControllerScrollByRequestedEventArgs>? _by;
		TypedEventHandler<IScrollController, ScrollControllerScrollToRequestedEventArgs>? _to;
		TypedEventHandler<IScrollController, object>? _canScrollChanged;

		public BarController(AnnotatedScrollBar bar)
		{
			_bar = bar;
		}

		public bool CanScroll => _bar._scrollable;

		public bool IsScrollingWithMouse => false;

		/// <summary>Null: the bar is not panned.</summary>
		public IScrollControllerPanningInfo PanningInfo => null!;

		public event TypedEventHandler<IScrollController, ScrollControllerAddScrollVelocityRequestedEventArgs>
			AddScrollVelocityRequested
		{
			add => _velocity += value;
			remove => _velocity -= value;
		}

		public event TypedEventHandler<IScrollController, object> CanScrollChanged
		{
			add => _canScrollChanged += value;
			remove => _canScrollChanged -= value;
		}

		public event TypedEventHandler<IScrollController, object> IsScrollingWithMouseChanged
		{
			add { }
			remove { }
		}

		public event TypedEventHandler<IScrollController, ScrollControllerScrollByRequestedEventArgs> ScrollByRequested
		{
			add => _by += value;
			remove => _by -= value;
		}

		public event TypedEventHandler<IScrollController, ScrollControllerScrollToRequestedEventArgs> ScrollToRequested
		{
			add => _to += value;
			remove => _to -= value;
		}

		public CompositionAnimation GetScrollAnimation(
			int correlationId, Vector2 startPosition, Vector2 endPosition, CompositionAnimation defaultAnimation) =>
			defaultAnimation;

		public void NotifyRequestedScrollCompleted(int correlationId)
		{
		}

		public void SetIsScrollable(bool isScrollable)
		{
			if (_bar._scrollable == isScrollable)
				return;
			_bar._scrollable = isScrollable;
			_bar.ApplyEnabled();
			_canScrollChanged?.Invoke(this, null!);
		}

		public void SetValues(double minOffset, double maxOffset, double offset, double viewportLength)
		{
			_bar._min = minOffset;
			_bar._max = maxOffset;
			_bar._offset = offset;
			_bar.ApplyRange();
		}

		public void RaiseScrollTo(double offset, ScrollingAnimationMode mode) =>
			_to?.Invoke(this, new ScrollControllerScrollToRequestedEventArgs(offset, new ScrollingScrollOptions(mode)));

		public void RaiseScrollBy(double delta) =>
			_by?.Invoke(this, new ScrollControllerScrollByRequestedEventArgs(delta,
				new ScrollingScrollOptions(ScrollingAnimationMode.Auto)));
	}
}
