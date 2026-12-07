using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Range selection (<see cref="SelectRange"/>, <see cref="DeselectRange"/>, <see cref="SelectedRanges"/>), the check
/// boxes of the multiple mode, selection that follows focus, the transitions of the header and footer, and the members
/// that have nothing to act on here (touch swipe, scrolling placeholders, container update budget, drag source).
/// </summary>
public partial class ListViewBase
{
	public static DependencyProperty HeaderTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTransitions), typeof(TransitionCollection), typeof(ListViewBase),
		new PropertyMetadata(null!, (d, e) => ((ListViewBase)d).ApplyHeaderFooterTransitions()));

	public static DependencyProperty FooterTransitionsProperty { get; } = DependencyProperty.Register(
		nameof(FooterTransitions), typeof(TransitionCollection), typeof(ListViewBase),
		new PropertyMetadata(null!, (d, e) => ((ListViewBase)d).ApplyHeaderFooterTransitions()));

	public static DependencyProperty IsMultiSelectCheckBoxEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsMultiSelectCheckBoxEnabled), typeof(bool), typeof(ListViewBase),
		new PropertyMetadata(true, (d, e) => ((ListViewBase)d).RefreshItemStates()));

	public static DependencyProperty SingleSelectionFollowsFocusProperty { get; } = DependencyProperty.Register(
		nameof(SingleSelectionFollowsFocus), typeof(bool), typeof(ListViewBase), new PropertyMetadata(true));

	public static DependencyProperty IsSwipeEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsSwipeEnabled), typeof(bool), typeof(ListViewBase), new PropertyMetadata(true));

	public static DependencyProperty ShowsScrollingPlaceholdersProperty { get; } = DependencyProperty.Register(
		nameof(ShowsScrollingPlaceholders), typeof(bool), typeof(ListViewBase), new PropertyMetadata(true));

	/// <summary>The transitions played when the header appears (as the theme transitions of its element).</summary>
	public TransitionCollection HeaderTransitions
	{
		get => (TransitionCollection)GetValue(HeaderTransitionsProperty);
		set => SetValue(HeaderTransitionsProperty, value);
	}

	/// <summary>The transitions played when the footer appears (as the theme transitions of its element).</summary>
	public TransitionCollection FooterTransitions
	{
		get => (TransitionCollection)GetValue(FooterTransitionsProperty);
		set => SetValue(FooterTransitionsProperty, value);
	}

	/// <summary>
	/// Whether the Multiple mode shows a check box in each container (the <c>MultiSelectEnabled</c> visual state of the
	/// item template). With false the items of the Multiple mode still toggle on a tap but show no check box.
	/// </summary>
	public bool IsMultiSelectCheckBoxEnabled
	{
		get => (bool)GetValue(IsMultiSelectCheckBoxEnabledProperty);
		set => SetValue(IsMultiSelectCheckBoxEnabledProperty, value);
	}

	/// <summary>
	/// In the Single mode: whether the arrow keys select the item they move to (true, the default) or only move the
	/// focus, which Space then selects.
	/// </summary>
	public bool SingleSelectionFollowsFocus
	{
		get => (bool)GetValue(SingleSelectionFollowsFocusProperty);
		set => SetValue(SingleSelectionFollowsFocusProperty, value);
	}

	/// <summary>Stored only: the layer has no touch swipe gesture to enable.</summary>
	public bool IsSwipeEnabled
	{
		get => (bool)GetValue(IsSwipeEnabledProperty);
		set => SetValue(IsSwipeEnabledProperty, value);
	}

	/// <summary>Stored only: containers are realized with their content at once, so there is no placeholder to show.</summary>
	public bool ShowsScrollingPlaceholders
	{
		get => (bool)GetValue(ShowsScrollingPlaceholdersProperty);
		set => SetValue(ShowsScrollingPlaceholdersProperty, value);
	}

	/// <summary>The selected items as runs of consecutive indexes, ascending.</summary>
	public IReadOnlyList<ItemIndexRange> SelectedRanges => Ranges(SelectedIndexes).ToList();

	/// <summary>The time budget of a container update; stored in <see cref="DesiredContainerUpdateDuration"/>.</summary>
	internal TimeSpan DesiredContainerUpdateDuration { get; private set; }

	/// <summary>
	/// Adds the items of the range to the selection. A mode that allows one selected item selects the first item of the
	/// range; the None mode ignores the call. The indexes outside the items are skipped.
	/// </summary>
	public void SelectRange(ItemIndexRange itemIndexRange)
	{
		if (itemIndexRange == null) throw new ArgumentNullException(nameof(itemIndexRange));
		var range = RangeIndexes(itemIndexRange).ToList();
		if (range.Count == 0 || !SelectionEnabled)
			return;
		SetSelection(AllowsMultipleSelection ? SelectedIndexes.Concat(range) : range.Take(1));
	}

	/// <summary>Removes the items of the range from the selection.</summary>
	public void DeselectRange(ItemIndexRange itemIndexRange)
	{
		if (itemIndexRange == null) throw new ArgumentNullException(nameof(itemIndexRange));
		var range = new HashSet<int>(RangeIndexes(itemIndexRange));
		SetSelection(SelectedIndexes.Where(i => !range.Contains(i)).ToList());
	}

	/// <summary>Whether a drag that started in this list is under way; the layer has no drag and drop, so false.</summary>
	public bool IsDragSource() => false;

	/// <summary>
	/// Sets the time a container update may take. Containers are all realized at once here, so the value is only kept
	/// (a zero or negative duration is accepted as in WinUI, where it means no limit).
	/// </summary>
	public void SetDesiredContainerUpdateDuration(TimeSpan duration) => DesiredContainerUpdateDuration = duration;

	static IEnumerable<int> RangeIndexes(ItemIndexRange range) =>
		range.Length == 0 ? Enumerable.Empty<int>() : Enumerable.Range(range.FirstIndex, (int)range.Length);

	/// <summary>Called after the header or footer changed (and when their transitions did): hands them to the hosts.</summary>
	internal void ApplyHeaderFooterTransitions()
	{
		var hosts = Presenter.LogicalChildren.OfType<ContentPresenter>().ToList();
		if (hosts.Count == 0)
			return;
		if (Header != null)
			hosts[0].Transitions = HeaderTransitions;
		if (Footer != null && (Header == null ? hosts.Count > 0 : hosts.Count > 1))
			hosts[hosts.Count - 1].Transitions = FooterTransitions;
	}

	/// <summary>Whether the keyboard focus moving to an item of the Single mode selects it.</summary>
	bool SelectionFollowsFocus => SelectionMode != ListViewSelectionMode.Single || SingleSelectionFollowsFocus;

	/// <summary>Whether the containers show the check boxes of the multiple mode.</summary>
	internal bool ShowsMultiSelectCheckBoxes =>
		SelectionMode == ListViewSelectionMode.Multiple && IsMultiSelectCheckBoxEnabled;
}
