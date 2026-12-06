using System;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// Values a ListViewItem template reads. <see cref="DragItemsCount"/> is the number of items of a drag started from
/// the item; the layer has no drag of list items, so it is always 0.
/// </summary>
public sealed class ListViewItemTemplateSettings : DependencyObject
{
	internal ListViewItemTemplateSettings()
	{
	}

	public int DragItemsCount { get; internal set; }
}

/// <summary>Values a GridViewItem template reads (see <see cref="ListViewItemTemplateSettings"/>).</summary>
public sealed class GridViewItemTemplateSettings : DependencyObject
{
	internal GridViewItemTemplateSettings()
	{
	}

	public int DragItemsCount { get; internal set; }
}

/// <summary>
/// The pane sizes a SplitView template uses, from <c>OpenPaneLength</c> and <c>CompactPaneLength</c>: the open and
/// compact lengths as grid lengths, the open length less the compact one, and the negated lengths.
/// </summary>
public sealed class SplitViewTemplateSettings : DependencyObject
{
	internal SplitViewTemplateSettings()
	{
	}

	public GridLength CompactPaneGridLength { get; internal set; }

	public double NegativeOpenPaneLength { get; internal set; }

	public double NegativeOpenPaneLengthMinusCompactLength { get; internal set; }

	public GridLength OpenPaneGridLength { get; internal set; }

	public double OpenPaneLength { get; internal set; }

	public double OpenPaneLengthMinusCompactLength { get; internal set; }

	internal void Set(double open, double compact)
	{
		OpenPaneLength = open;
		OpenPaneGridLength = new GridLength(open);
		CompactPaneGridLength = new GridLength(compact);
		OpenPaneLengthMinusCompactLength = open - compact;
		NegativeOpenPaneLength = -open;
		NegativeOpenPaneLengthMinusCompactLength = -(open - compact);
	}
}

/// <summary>
/// What a CalendarView template reads about the view being shown: the header text, the names of the weekdays from
/// the first day of the week, whether the view can zoom out (<see cref="HasMoreViews"/>) and whether there are dates
/// before or after the shown ones within MinDate and MaxDate. The geometry members (CenterX, CenterY, ClipRect,
/// MinViewWidth) belong to the animations and sizing of the native control and stay at their defaults.
/// </summary>
public sealed class CalendarViewTemplateSettings : DependencyObject
{
	internal CalendarViewTemplateSettings()
	{
	}

	public double CenterX { get; internal set; }

	public double CenterY { get; internal set; }

	public global::Windows.Foundation.Rect ClipRect { get; internal set; }

	public bool HasMoreContentAfter { get; internal set; }

	public bool HasMoreContentBefore { get; internal set; }

	public bool HasMoreViews { get; internal set; }

	public string HeaderText { get; internal set; } = string.Empty;

	public double MinViewWidth { get; internal set; }

	public string WeekDay1 { get; internal set; } = string.Empty;

	public string WeekDay2 { get; internal set; } = string.Empty;

	public string WeekDay3 { get; internal set; } = string.Empty;

	public string WeekDay4 { get; internal set; } = string.Empty;

	public string WeekDay5 { get; internal set; } = string.Empty;

	public string WeekDay6 { get; internal set; } = string.Empty;

	public string WeekDay7 { get; internal set; } = string.Empty;
}

/// <summary>
/// What a MenuFlyoutItem template reads: <see cref="KeyboardAcceleratorTextMinWidth"/> is the width of the item's
/// keyboard accelerator text (0 without one).
/// </summary>
public sealed class MenuFlyoutItemTemplateSettings : DependencyObject
{
	internal MenuFlyoutItemTemplateSettings()
	{
	}

	public double KeyboardAcceleratorTextMinWidth { get; internal set; }
}

/// <summary>
/// What a CommandBar template reads. Only <see cref="EffectiveOverflowButtonVisibility"/> is filled (from
/// OverflowButtonVisibility and the secondary commands): the layer shows the overflow commands in a flyout, so the
/// sizes and offsets of the native overflow popup have no counterpart and stay 0.
/// </summary>
public sealed class CommandBarTemplateSettings : DependencyObject
{
	internal CommandBarTemplateSettings()
	{
	}

	public double ContentHeight { get; internal set; }

	public Visibility EffectiveOverflowButtonVisibility { get; internal set; }

	public double NegativeOverflowContentHeight { get; internal set; }

	public global::Windows.Foundation.Rect OverflowContentClipRect { get; internal set; }

	public double OverflowContentCompactYTranslation { get; internal set; }

	public double OverflowContentHeight { get; internal set; }

	public double OverflowContentHiddenYTranslation { get; internal set; }

	public double OverflowContentHorizontalOffset { get; internal set; }

	public double OverflowContentMaxHeight { get; internal set; }

	public double OverflowContentMaxWidth { get; internal set; }

	public double OverflowContentMinWidth { get; internal set; }

	public double OverflowContentMinimalYTranslation { get; internal set; }
}
