using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Data;

/// <summary>
/// Implemented by an <c>ItemsSource</c> that wants to know which items a list shows. The list calls
/// <see cref="RangesChanged(ItemIndexRange, IReadOnlyList{ItemIndexRange})"/> when the range of items in view changes,
/// and <see cref="IDisposable.Dispose"/> when the source is replaced.
/// </summary>
public interface IItemsRangeInfo : IDisposable
{
	/// <param name="visibleRange">The items whose containers intersect the viewport.</param>
	/// <param name="trackedItems">The ranges the source should keep ready: the visible range plus a buffer.</param>
	void RangesChanged(ItemIndexRange visibleRange, IReadOnlyList<ItemIndexRange> trackedItems);
}

/// <summary>
/// Implemented by an <c>ItemsSource</c> that owns the selection state of a list. A list asks it which items are
/// selected (<see cref="GetSelectedRanges"/>, <see cref="IsSelected(int)"/>) and tells it about every change the user or
/// the app makes through the control.
/// </summary>
public interface ISelectionInfo
{
	void SelectRange(ItemIndexRange itemIndexRange);

	void DeselectRange(ItemIndexRange itemIndexRange);

	bool IsSelected(int index);

	IReadOnlyList<ItemIndexRange> GetSelectedRanges();
}
