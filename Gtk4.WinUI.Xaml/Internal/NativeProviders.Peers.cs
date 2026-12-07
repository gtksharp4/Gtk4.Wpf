using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>Patterns of the controls whose peers are in <c>Automation.Peers</c> and act on the control's own state.</summary>
static partial class NativeProviders
{
	/// <summary>The nearest ancestor of <paramref name="element"/> of type <typeparamref name="T"/>, or <c>null</c>.</summary>
	public static T? AncestorOf<T>(DependencyObject element) where T : class
	{
		for (var node = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(element); node != null; node = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node))
			if (node is T found)
				return found;
		return null;
	}

	/// <summary>ExpandCollapse of an element that opens a flyout: a leaf without one, expanded while it is open.</summary>
	public sealed class FlyoutExpand : IExpandCollapseProvider
	{
		readonly FrameworkElement _owner;
		readonly Func<FlyoutBase?> _flyout;

		public FlyoutExpand(FrameworkElement owner, Func<FlyoutBase?> flyout)
		{
			_owner = owner;
			_flyout = flyout;
		}

		public bool HasFlyout => _flyout() != null;

		public ExpandCollapseState ExpandCollapseState => _flyout() is not { } flyout ? ExpandCollapseState.LeafNode
			: flyout.IsOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

		public void Collapse()
		{
			RequireEnabled(_owner);
			_flyout()?.Hide();
		}

		public void Expand()
		{
			RequireEnabled(_owner);
			if (_flyout() is { IsOpen: false } flyout)
				flyout.ShowAt(_owner);
		}
	}

	/// <summary>ExpandCollapse and Toggle of an app bar: open is expanded and toggled on.</summary>
	public sealed class AppBarOpen : IExpandCollapseProvider, IToggleProvider
	{
		readonly AppBar _bar;

		public AppBarOpen(AppBar bar) => _bar = bar;

		public ExpandCollapseState ExpandCollapseState =>
			_bar.IsOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

		public ToggleState ToggleState => _bar.IsOpen ? ToggleState.On : ToggleState.Off;

		public void Collapse()
		{
			RequireEnabled(_bar);
			_bar.IsOpen = false;
		}

		public void Expand()
		{
			RequireEnabled(_bar);
			_bar.IsOpen = true;
		}

		public void Toggle()
		{
			RequireEnabled(_bar);
			_bar.IsOpen = !_bar.IsOpen;
		}
	}

	/// <summary>RangeValue of a rating: 0 to the maximum rating (an unset rating, -1, reads as 0); it is read only like the control.</summary>
	public sealed class RatingRange : IRangeValueProvider
	{
		readonly RatingControl _rating;

		public RatingRange(RatingControl rating) => _rating = rating;

		public bool IsReadOnly => _rating.IsReadOnly;

		public double LargeChange => 1;

		public double Maximum => _rating.MaxRating;

		public double Minimum => 0;

		public double SmallChange => 1;

		public double Value => Math.Max(Minimum, _rating.Value);

		public void SetValue(double value)
		{
			RequireEnabled(_rating);
			if (_rating.IsReadOnly)
				throw new InvalidOperationException("The rating is read only.");
			if (value < Minimum || value > Maximum)
				throw new ArgumentOutOfRangeException(nameof(value));
			_rating.Value = value;
		}
	}

	/// <summary>RangeValue of a range control whose engine element has no range pattern: the control's own state.</summary>
	public sealed class OwnerRange : IRangeValueProvider
	{
		readonly RangeBase _range;

		public OwnerRange(RangeBase range) => _range = range;

		public bool IsReadOnly => false;

		public double LargeChange => _range.LargeChange;

		public double Maximum => _range.Maximum;

		public double Minimum => _range.Minimum;

		public double SmallChange => _range.SmallChange;

		public double Value => _range.Value;

		public void SetValue(double value)
		{
			RequireEnabled(_range);
			if (value < Minimum || value > Maximum)
				throw new ArgumentOutOfRangeException(nameof(value));
			_range.Value = value;
		}
	}

	/// <summary>RangeValue of a progress ring: always read only.</summary>
	public sealed class RingRange : IRangeValueProvider
	{
		readonly ProgressRing _ring;

		public RingRange(ProgressRing ring) => _ring = ring;

		public bool IsReadOnly => true;

		public double LargeChange => 0;

		public double Maximum => _ring.Maximum;

		public double Minimum => _ring.Minimum;

		public double SmallChange => 0;

		public double Value => _ring.Value;

		public void SetValue(double value) => throw new InvalidOperationException("A progress ring is read only.");
	}

	/// <summary>Toggle of a semantic zoom: on while the zoomed-out view is active.</summary>
	public sealed class ZoomToggle : IToggleProvider
	{
		readonly SemanticZoom _zoom;

		public ZoomToggle(SemanticZoom zoom) => _zoom = zoom;

		public ToggleState ToggleState => _zoom.IsZoomedInViewActive ? ToggleState.Off : ToggleState.On;

		public void Toggle()
		{
			RequireEnabled(_zoom);
			_zoom.ToggleActiveView();
		}
	}

	/// <summary>SelectionItem of a pivot page: the page is the pivot's selected one.</summary>
	public sealed class PivotPageSelection : ISelectionItemProvider
	{
		readonly PivotItem _page;

		public PivotPageSelection(PivotItem page) => _page = page;

		int Index => _page.Owner?.Items.IndexOf(_page) ?? -1;

		public bool IsSelected => Index >= 0 && _page.Owner!.SelectedIndex == Index;

		public IRawElementProviderSimple SelectionContainer => ProviderOf(_page.Owner)!;

		public void Select()
		{
			RequireEnabled(_page);
			if (Index >= 0)
				_page.Owner!.SelectedIndex = Index;
		}

		public void AddToSelection() => Select();

		public void RemoveFromSelection() =>
			throw new InvalidOperationException("A pivot always has a selected page.");
	}

	/// <summary>Selection of a pivot: its selected page.</summary>
	public sealed class PivotSelection : ISelectionProvider
	{
		readonly Pivot _pivot;

		public PivotSelection(Pivot pivot) => _pivot = pivot;

		public bool CanSelectMultiple => false;

		public bool IsSelectionRequired => true;

		public IRawElementProviderSimple[] GetSelection() =>
			_pivot.SelectedIndex >= 0 && ProviderOf(_pivot.ContainerFromIndex(_pivot.SelectedIndex) as UIElement) is { } p
				? new[] { p } : Array.Empty<IRawElementProviderSimple>();
	}

	/// <summary>Scroll of a pivot: horizontal, one page a step; the percent is the position of the selected page.</summary>
	public sealed class PivotScroll : IScrollProvider
	{
		const double NoScroll = -1;
		readonly Pivot _pivot;

		public PivotScroll(Pivot pivot) => _pivot = pivot;

		int Count => _pivot.Items.Count;

		public bool HorizontallyScrollable => Count > 1;

		public bool VerticallyScrollable => false;

		public double HorizontalViewSize => Count > 0 ? 100.0 / Count : 100;

		public double VerticalViewSize => 100;

		public double HorizontalScrollPercent =>
			Count > 1 && _pivot.SelectedIndex >= 0 ? 100.0 * _pivot.SelectedIndex / (Count - 1) : NoScroll;

		public double VerticalScrollPercent => NoScroll;

		public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount)
		{
			RequireEnabled(_pivot);
			if (verticalAmount != ScrollAmount.NoAmount)
				throw new InvalidOperationException("A pivot does not scroll vertically.");
			int step = horizontalAmount switch
			{
				ScrollAmount.LargeIncrement or ScrollAmount.SmallIncrement => 1,
				ScrollAmount.LargeDecrement or ScrollAmount.SmallDecrement => -1,
				_ => 0,
			};
			if (step != 0 && Count > 0)
				_pivot.SelectedIndex = Math.Max(0, Math.Min(Count - 1, Math.Max(0, _pivot.SelectedIndex) + step));
		}

		public void SetScrollPercent(double horizontalPercent, double verticalPercent)
		{
			RequireEnabled(_pivot);
			if (verticalPercent != NoScroll)
				throw new InvalidOperationException("A pivot does not scroll vertically.");
			if (horizontalPercent == NoScroll || Count == 0)
				return;
			if (horizontalPercent < 0 || horizontalPercent > 100)
				throw new ArgumentOutOfRangeException(nameof(horizontalPercent));
			_pivot.SelectedIndex = (int)Math.Round(horizontalPercent / 100.0 * (Count - 1));
		}
	}

#if !GTK4_UWP
	/// <summary>Selection of an items view: the selected elements.</summary>
	public sealed class ItemsViewSelection : ISelectionProvider
	{
		readonly ItemsView _view;

		public ItemsViewSelection(ItemsView view) => _view = view;

		public bool CanSelectMultiple => _view.SelectionMode is ItemsViewSelectionMode.Multiple or ItemsViewSelectionMode.Extended;

		public bool IsSelectionRequired => false;

		public IRawElementProviderSimple[] GetSelection() =>
			_view.SelectedElements.Select(ProviderOf).OfType<IRawElementProviderSimple>().ToArray();
	}
#endif

#if !GTK4_UWP
	/// <summary>SelectionItem and Invoke of an item container: its own state, or the selection of the view or bar around it.</summary>
	public sealed class ContainerSelection : ISelectionItemProvider, IInvokeProvider
	{
		readonly ItemContainer _item;

		public ContainerSelection(ItemContainer item) => _item = item;

		ItemsView? View => AncestorOf<ItemsView>(_item);

		SelectorBar? Bar => (_item as SelectorBarItem)?.Owner;

		public bool IsSelected => _item.IsSelected;

		public IRawElementProviderSimple SelectionContainer => ProviderOf((UIElement?)View ?? Bar)!;

		public void Select()
		{
			RequireEnabled(_item);
			if (View is { } view && view.SelectionMode != ItemsViewSelectionMode.None)
				view.HandleElementTap(_item, false, false);
			else
				_item.IsSelected = true;
		}

		public void AddToSelection()
		{
			RequireEnabled(_item);
			if (View is { } view)
			{
				if (view.SelectionMode is not (ItemsViewSelectionMode.Multiple or ItemsViewSelectionMode.Extended)
					&& view.SelectedElements.Count > 0 && !IsSelected)
					throw new InvalidOperationException("The view allows only one selected item.");
				if (!IsSelected)
					view.HandleElementTap(_item, true, false);
			}
			else
				_item.IsSelected = true;
		}

		public void RemoveFromSelection()
		{
			RequireEnabled(_item);
			if (View is { } view)
			{
				if (IsSelected)
					view.HandleElementTap(_item, true, false);
			}
			else if (Bar != null)
				throw new InvalidOperationException("A selector bar always has a selected item once one is chosen.");
			else
				_item.IsSelected = false;
		}

		public void Invoke() => Select();
	}
#endif

	/// <summary>Invoke of a menu item: it is activated as a click would, then the menu closes.</summary>
	public sealed class MenuItemInvoke : IInvokeProvider
	{
		readonly MenuFlyoutItem _item;

		public MenuItemInvoke(MenuFlyoutItem item) => _item = item;

		public void Invoke()
		{
			RequireEnabled(_item);
			_item.Activate();
		}
	}

#if !GTK4_UWP
	/// <summary>ExpandCollapse of a split menu item: its submenu.</summary>
	public sealed class SplitMenuExpand : IExpandCollapseProvider
	{
		readonly SplitMenuFlyoutItem _item;

		public SplitMenuExpand(SplitMenuFlyoutItem item) => _item = item;

		public ExpandCollapseState ExpandCollapseState => _item.Items.Count == 0 ? ExpandCollapseState.LeafNode
			: _item.IsSubmenuOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

		public void Collapse()
		{
			RequireEnabled(_item);
			_item.CloseSubmenu();
		}

		public void Expand()
		{
			RequireEnabled(_item);
			if (_item.Items.Count > 0 && !_item.IsSubmenuOpen)
				_item.ToggleSubmenu();
		}
	}
#endif
}
