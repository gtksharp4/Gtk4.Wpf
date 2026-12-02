using System.Collections.Generic;

namespace System.Windows.Controls.Primitives;

/// <summary>
/// Lays out the parts of a scroll bar or slider: a <see cref="Thumb"/> between two <see cref="RepeatButton"/>s
/// whose sizes follow <see cref="Value"/>. The layout lives in <c>Track.Layout.cs</c>.
/// </summary>
/// <remarks>
/// Gap: the parts are hosted as children but not positioned on screen; the Fluent ScrollBar template is a theme
/// template on a native scroll bar and is never drawn.
/// </remarks>
public partial class Track : FrameworkElement
{
	/// <summary>Identifies <see cref="Orientation"/>. Default: Horizontal.</summary>
	public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(Track),
		new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure,
			(d, _) => ((Track)d).InvalidateMeasure()));

	/// <summary>Identifies <see cref="Minimum"/>.</summary>
	public static readonly DependencyProperty MinimumProperty = RangeBase.MinimumProperty.AddOwner(
		typeof(Track), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsArrange,
			OnArrangeAffected));

	/// <summary>Identifies <see cref="Maximum"/>.</summary>
	public static readonly DependencyProperty MaximumProperty = RangeBase.MaximumProperty.AddOwner(
		typeof(Track), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsArrange,
			OnArrangeAffected));

	/// <summary>Identifies <see cref="Value"/>.</summary>
	public static readonly DependencyProperty ValueProperty = RangeBase.ValueProperty.AddOwner(
		typeof(Track), new FrameworkPropertyMetadata(0.0,
			FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsArrange, OnArrangeAffected));

	/// <summary>Identifies <see cref="ViewportSize"/>. NaN (the default) selects slider layout.</summary>
	public static readonly DependencyProperty ViewportSizeProperty = DependencyProperty.Register(
		nameof(ViewportSize), typeof(double), typeof(Track),
		new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsMeasure,
			(d, _) => ((Track)d).InvalidateMeasure()),
		value => value is double d && (d >= 0.0 || double.IsNaN(d)));

	/// <summary>Identifies <see cref="IsDirectionReversed"/>.</summary>
	public static readonly DependencyProperty IsDirectionReversedProperty = DependencyProperty.Register(
		nameof(IsDirectionReversed), typeof(bool), typeof(Track),
		new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsArrange, OnArrangeAffected));

	static void OnArrangeAffected(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((Track)d).InvalidateArrange();

	/// <summary>Whether the track is laid out horizontally or vertically.</summary>
	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty)!;
		set => SetValue(OrientationProperty, value);
	}

	/// <summary>The lower bound of the range.</summary>
	public double Minimum
	{
		get => (double)GetValue(MinimumProperty)!;
		set => SetValue(MinimumProperty, value);
	}

	/// <summary>The upper bound of the range.</summary>
	public double Maximum
	{
		get => (double)GetValue(MaximumProperty)!;
		set => SetValue(MaximumProperty, value);
	}

	/// <summary>The current value.</summary>
	public double Value
	{
		get => (double)GetValue(ValueProperty)!;
		set => SetValue(ValueProperty, value);
	}

	/// <summary>The size of the viewport in value units; NaN lays the track out as a slider.</summary>
	public double ViewportSize
	{
		get => (double)GetValue(ViewportSizeProperty)!;
		set => SetValue(ViewportSizeProperty, value);
	}

	/// <summary>Whether values increase toward the start (top or left) instead of the end.</summary>
	public bool IsDirectionReversed
	{
		get => (bool)GetValue(IsDirectionReversedProperty)!;
		set => SetValue(IsDirectionReversedProperty, value);
	}

	// ── Components ───────────────────────────────────────────────────────────

	// Slots: 0 decrease button, 1 thumb, 2 increase button.
	readonly UIElement?[] _parts = new UIElement?[3];

	/// <summary>The repeat button on the decreasing side of the thumb.</summary>
	public RepeatButton? DecreaseRepeatButton
	{
		get => (RepeatButton?)_parts[0];
		set => UpdateComponent(0, value);
	}

	/// <summary>The draggable thumb.</summary>
	public Thumb? Thumb
	{
		get => (Thumb?)_parts[1];
		set => UpdateComponent(1, value);
	}

	/// <summary>The repeat button on the increasing side of the thumb.</summary>
	public RepeatButton? IncreaseRepeatButton
	{
		get => (RepeatButton?)_parts[2];
		set => UpdateComponent(2, value);
	}

	void UpdateComponent(int slot, UIElement? value)
	{
		var old = _parts[slot];
		if (ReferenceEquals(old, value)) return;
		if (value != null && slot != 1
			&& ReferenceEquals(_parts[slot == 0 ? 2 : 0], value))
			throw new NotSupportedException("The decrease and increase repeat buttons must be different elements.");

		if (old != null)
		{
			RemoveVisualChild(old);
			old.LogicalParent = null;
		}
		_parts[slot] = value;
		if (value != null)
		{
			value.LogicalParent = this;
			AddVisualChild(value);
		}
		InvalidateMeasure();
	}

	/// <inheritdoc/>
	internal override IEnumerable<UIElement> VisualChildren
	{
		get
		{
			// Insertion order of WPF's UpdateComponent: the order the parts were assigned is not tracked, so the
			// slot order (decrease, thumb, increase) is used.
			foreach (var part in _parts)
				if (part != null) yield return part;
		}
	}
}
