using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Snap points and insertion indexes of the <see cref="StackPanel"/>. The snap points are along the orientation: with
/// <see cref="AreScrollSnapPointsRegular"/> one interval of the size of the first child (plus the spacing), else the
/// start, centre or end of each child. A ScrollViewer whose content is the panel settles on them.
/// </summary>
public partial class StackPanel : IScrollSnapPointsInfo, IInsertionPanel
{
	EventHandler<object>? _horizontalSnapPointsChanged;
	EventHandler<object>? _verticalSnapPointsChanged;

	public static DependencyProperty AreScrollSnapPointsRegularProperty { get; } = DependencyProperty.Register(
		nameof(AreScrollSnapPointsRegular), typeof(bool), typeof(StackPanel),
		new PropertyMetadata(false, (d, e) => ((StackPanel)d).RaiseSnapPointsChanged()));

	public static DependencyProperty BackgroundSizingProperty { get; } = DependencyProperty.Register(
		nameof(BackgroundSizing), typeof(BackgroundSizing), typeof(StackPanel),
		new PropertyMetadata(BackgroundSizing.InnerBorderEdge));

	/// <summary>Whether the snap points are one regular interval (the first child's size) instead of one per child.</summary>
	public bool AreScrollSnapPointsRegular
	{
		get => (bool)GetValue(AreScrollSnapPointsRegularProperty);
		set => SetValue(AreScrollSnapPointsRegularProperty, value);
	}

	/// <summary>Stored only: the peer always paints the background under the border (OuterBorderEdge).</summary>
	public BackgroundSizing BackgroundSizing
	{
		get => (BackgroundSizing)GetValue(BackgroundSizingProperty);
		set => SetValue(BackgroundSizingProperty, value);
	}

	public bool AreHorizontalSnapPointsRegular => Orientation == Orientation.Horizontal && AreScrollSnapPointsRegular;

	public bool AreVerticalSnapPointsRegular => Orientation == Orientation.Vertical && AreScrollSnapPointsRegular;

	public event EventHandler<object> HorizontalSnapPointsChanged
	{
		add => _horizontalSnapPointsChanged += value;
		remove => _horizontalSnapPointsChanged -= value;
	}

	public event EventHandler<object> VerticalSnapPointsChanged
	{
		add => _verticalSnapPointsChanged += value;
		remove => _verticalSnapPointsChanged -= value;
	}

	/// <summary>The start of each child along the orientation, and the size of each one.</summary>
	List<(double Start, double Size)> ChildSpans()
	{
		bool vertical = Orientation == Orientation.Vertical;
		var spans = new List<(double, double)>();
		double at = vertical ? Padding.Top : Padding.Left;
		foreach (var child in Children)
		{
			if (child.Visibility == Visibility.Collapsed)
				continue;
			double size = vertical ? child.Peer.ActualHeight : child.Peer.ActualWidth;
			spans.Add((at, size));
			at += size + Spacing;
		}
		return spans;
	}

	public IReadOnlyList<float> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment alignment)
	{
		var points = new List<float>();
		if (orientation != Orientation)
			return points;
		foreach (var (start, size) in ChildSpans())
			points.Add((float)(alignment == SnapPointsAlignment.Near ? start
				: alignment == SnapPointsAlignment.Center ? start + size / 2 : start + size));
		return points;
	}

	/// <summary>The interval between snap points (0 when they are not regular or along the other axis) and the first one.</summary>
	public float GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment alignment, out float offset)
	{
		offset = 0;
		var spans = ChildSpans();
		if (orientation != Orientation || !AreScrollSnapPointsRegular || spans.Count == 0)
			return 0;
		var (start, size) = spans[0];
		offset = (float)(alignment == SnapPointsAlignment.Near ? start
			: alignment == SnapPointsAlignment.Center ? start + size / 2 : start + size);
		return (float)(size + Spacing);
	}

	/// <summary>The indexes of the children before and after an insertion at the position; -1 for none.</summary>
	public void GetInsertionIndexes(Point position, out int first, out int second)
	{
		double along = Orientation == Orientation.Vertical ? position.Y : position.X;
		var spans = ChildSpans();
		first = spans.Count - 1;
		second = -1;
		for (int i = 0; i < spans.Count; i++)
			if (along < spans[i].Start + spans[i].Size / 2)
			{
				first = i - 1;
				second = i;
				break;
			}
	}

	void RaiseSnapPointsChanged()
	{
		if (Orientation == Orientation.Vertical)
			_verticalSnapPointsChanged?.Invoke(this, null!);
		else
			_horizontalSnapPointsChanged?.Invoke(this, null!);
	}

	internal override void OnChildrenChanged() => RaiseSnapPointsChanged();
}
