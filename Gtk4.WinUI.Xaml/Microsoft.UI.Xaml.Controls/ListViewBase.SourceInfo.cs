using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Data;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// An <c>ItemsSource</c> that implements <see cref="ISelectionInfo"/> owns the selection: the list takes its selected
/// ranges from the source whenever the items change, and passes every change of the selection (tap, keyboard, code)
/// to <see cref="ISelectionInfo.SelectRange(ItemIndexRange)"/> and
/// <see cref="ISelectionInfo.DeselectRange(ItemIndexRange)"/>. An <c>ItemsSource</c> that implements
/// <see cref="IItemsRangeInfo"/> is told the items in view (<see cref="IItemsRangeInfo.RangesChanged"/>) after every
/// scroll, resize and change of the items, and is disposed when the source is replaced.
/// </summary>
/// <remarks>
/// Deviation: WinUI sizes the tracked ranges by <c>ItemsStackPanel.CacheLength</c>; here the tracked range is the
/// visible range plus as many items again before and after it. Only containers that are realized and laid out count
/// as visible.
/// </remarks>
public partial class ListViewBase
{
	IItemsRangeInfo? _rangeInfo;
	int _rangeFirst = -1;
	uint _rangeLength;
	bool _rangeHooked;
	bool _rangeScheduled;
	bool _applyingSourceSelection;

	internal override void OnSelectionApplied(IReadOnlyList<int> removed, IReadOnlyList<int> added)
	{
		if (_applyingSourceSelection || Items.SourceObject is not ISelectionInfo info)
			return;
		foreach (var range in Ranges(removed))
			info.DeselectRange(range);
		foreach (var range in Ranges(added))
			info.SelectRange(range);
	}

	/// <summary>Called when the items changed: re-reads the source's selection and reports the visible range.</summary>
	void OnSourceInfoChanged()
	{
		SyncSelectionFromSource();
		if (!ReferenceEquals(_rangeInfo, Items.SourceObject as IItemsRangeInfo))
		{
			var old = _rangeInfo;
			_rangeInfo = Items.SourceObject as IItemsRangeInfo;
			_rangeFirst = -1;
			_rangeLength = 0;
			old?.Dispose();
		}
		if (_rangeInfo != null)
			ScheduleRangeUpdate();
	}

	void SyncSelectionFromSource()
	{
		if (Items.SourceObject is not ISelectionInfo info)
			return;
		var indexes = info.GetSelectedRanges()
			.SelectMany(r => Enumerable.Range(r.FirstIndex, (int)r.Length)).Where(i => i >= 0 && i < Items.Count);
		_applyingSourceSelection = true;
		try
		{
			SetSelection(indexes);
		}
		finally
		{
			_applyingSourceSelection = false;
		}
	}

	/// <summary>Maximal runs of consecutive indexes.</summary>
	static IEnumerable<ItemIndexRange> Ranges(IReadOnlyList<int> indexes)
	{
		var sorted = indexes.OrderBy(i => i).ToList();
		for (int i = 0; i < sorted.Count;)
		{
			int j = i;
			while (j + 1 < sorted.Count && sorted[j + 1] == sorted[j] + 1)
				j++;
			yield return new ItemIndexRange(sorted[i], (uint)(j - i + 1));
			i = j + 1;
		}
	}

	void ScheduleRangeUpdate()
	{
		if (!_rangeHooked)
		{
			_rangeHooked = true;
			var scroll = (WpfC.ScrollViewer)Peer;
			scroll.ScrollChanged += (s, e) => UpdateRangeInfo();
			scroll.SizeChanged += (s, e) => ScheduleRangeUpdate();
			Peer.Loaded += (s, e) => ScheduleRangeUpdate();
		}
		if (_rangeScheduled)
			return;
		_rangeScheduled = true;
		_ = Peer.Dispatcher.BeginInvoke(new Action(() =>
		{
			_rangeScheduled = false;
			UpdateRangeInfo();
		}), Wpf.Threading.DispatcherPriority.ApplicationIdle);
	}

	void UpdateRangeInfo()
	{
		var info = _rangeInfo;
		if (info == null || !Peer.IsLoaded || !Presenter.Peer.IsLoaded)
			return;
		var scroll = (WpfC.ScrollViewer)Peer;
		double viewWidth = scroll.ViewportWidth > 0 ? scroll.ViewportWidth : scroll.ActualWidth;
		double viewHeight = scroll.ViewportHeight > 0 ? scroll.ViewportHeight : scroll.ActualHeight;
		if (viewWidth <= 0 || viewHeight <= 0)
			return;
		int first = -1, last = -1;
		for (int i = 0; i < Items.Count; i++)
		{
			if (ContainerFromIndex(i) is not UIElement container || !container.Peer.IsLoaded
				|| !container.Peer.Widget.ComputeBounds(Presenter.Peer.Widget, out var b))
				continue;
			bool inView = b.Y + b.Height > scroll.VerticalOffset && b.Y < scroll.VerticalOffset + viewHeight
				&& b.X + b.Width > scroll.HorizontalOffset && b.X < scroll.HorizontalOffset + viewWidth;
			if (!inView)
				continue;
			if (first < 0)
				first = i;
			last = i;
		}
		if (first < 0)
			return;
		uint length = (uint)(last - first + 1);
		if (first == _rangeFirst && length == _rangeLength)
			return;
		_rangeFirst = first;
		_rangeLength = length;
		int from = Math.Max(0, first - (int)length);
		int to = Math.Min(Items.Count - 1, last + (int)length);
		info.RangesChanged(new ItemIndexRange(first, length),
			new List<ItemIndexRange> { new ItemIndexRange(from, (uint)(to - from + 1)) });
	}
}
