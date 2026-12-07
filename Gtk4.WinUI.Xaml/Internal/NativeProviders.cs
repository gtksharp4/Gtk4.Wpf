using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>
/// The patterns of controls whose state lives in the WinUI control (selection, expansion, toggle switches) rather
/// than in the engine element behind it, so they act on the WinUI control's own properties.
/// </summary>
static partial class NativeProviders
{
	public static void RequireEnabled(UIElement element)
	{
		if (element is Control { IsEnabled: false })
			throw new global::System.Windows.Automation.ElementNotEnabledException();
	}

	public static IRawElementProviderSimple? ProviderOf(UIElement? element) =>
		element == null || FrameworkElementAutomationPeer.CreatePeerForElement(element) is not { } peer
			? null : new IRawElementProviderSimple(peer);

	/// <summary>SelectionItem of a container of a <see cref="Selector"/> (a list or combo box item).</summary>
	public sealed class SelectorItemSelection : ISelectionItemProvider
	{
		readonly SelectorItem _item;

		public SelectorItemSelection(SelectorItem item) => _item = item;

		Selector? Owner => ItemsControl.ItemsControlFromItemContainer(_item) as Selector;

		int Index => Owner?.IndexFromContainer(_item) ?? -1;

		public bool IsSelected => Owner is { } owner && owner.SelectedIndexes.Contains(Index);

		public IRawElementProviderSimple SelectionContainer => ProviderOf(Owner)!;

		public void Select()
		{
			RequireEnabled(_item);
			if (Owner is { } owner && Index >= 0)
				owner.SetSelection(new[] { Index });
		}

		public void AddToSelection()
		{
			RequireEnabled(_item);
			if (Owner is not { } owner || Index < 0 || owner.SelectedIndexes.Contains(Index))
				return;
			if (!owner.AllowsMultipleSelection && owner.SelectedIndexes.Count > 0)
				throw new InvalidOperationException("The list allows only one selected item.");
			owner.SetSelection(owner.SelectedIndexes.Append(Index));
		}

		public void RemoveFromSelection()
		{
			RequireEnabled(_item);
			if (Owner is { } owner)
				owner.SetSelection(owner.SelectedIndexes.Where(i => i != Index));
		}
	}

	/// <summary>SelectionItem of a navigation item: selecting it selects it in the view, as a tap would.</summary>
	public sealed class NavigationItemSelection : ISelectionItemProvider, IInvokeProvider
	{
		readonly NavigationViewItem _item;

		public NavigationItemSelection(NavigationViewItem item) => _item = item;

		public bool IsSelected => _item.IsSelected;

		public IRawElementProviderSimple SelectionContainer => ProviderOf(_item.Owner)!;

		public void Select()
		{
			RequireEnabled(_item);
			if (_item.Owner is { } view)
				view.SelectedItem = _item;
		}

		public void AddToSelection() => Select();

		public void RemoveFromSelection() =>
			throw new InvalidOperationException("A navigation view always has a selected item once one is chosen.");

		/// <summary>A tap: raises ItemInvoked and, when <c>SelectsOnInvoked</c>, selects the item.</summary>
		public void Invoke()
		{
			RequireEnabled(_item);
			_item.Owner?.OnItemInvoked(_item);
		}
	}

	/// <summary>Selection of a list: the selected containers' peers.</summary>
	public sealed class SelectorSelection : ISelectionProvider
	{
		readonly Selector _selector;

		public SelectorSelection(Selector selector) => _selector = selector;

		public bool CanSelectMultiple => _selector.AllowsMultipleSelection;

		public bool IsSelectionRequired => false;

		public IRawElementProviderSimple[] GetSelection() => _selector.SelectedIndexes
			.Select(i => ProviderOf(_selector.ContainerFromIndex(i) as UIElement)).OfType<IRawElementProviderSimple>().ToArray();
	}

	public sealed class ToggleSwitchToggle : IToggleProvider
	{
		readonly ToggleSwitch _switch;

		public ToggleSwitchToggle(ToggleSwitch toggle) => _switch = toggle;

		public ToggleState ToggleState => _switch.IsOn ? ToggleState.On : ToggleState.Off;

		public void Toggle()
		{
			RequireEnabled(_switch);
			_switch.IsOn = !_switch.IsOn;
		}
	}

#if !GTK4_UWP || GTK4_UWP_WINUI2
	public sealed class ExpanderExpand : IExpandCollapseProvider
	{
		readonly Expander _expander;

		public ExpanderExpand(Expander expander) => _expander = expander;

		public ExpandCollapseState ExpandCollapseState =>
			_expander.IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

		public void Collapse()
		{
			RequireEnabled(_expander);
			_expander.IsExpanded = false;
		}

		public void Expand()
		{
			RequireEnabled(_expander);
			_expander.IsExpanded = true;
		}
	}
#endif

	public sealed class NavigationItemExpand : IExpandCollapseProvider
	{
		readonly NavigationViewItem _item;

		public NavigationItemExpand(NavigationViewItem item) => _item = item;

		bool HasChildren => _item.MenuItems.Count > 0 || _item.HasUnrealizedChildren;

		public ExpandCollapseState ExpandCollapseState => !HasChildren ? ExpandCollapseState.LeafNode
			: _item.IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

		public void Collapse()
		{
			RequireEnabled(_item);
			if (!HasChildren) throw new InvalidOperationException("The item has no child items.");
			_item.IsExpanded = false;
		}

		public void Expand()
		{
			RequireEnabled(_item);
			if (!HasChildren) throw new InvalidOperationException("The item has no child items.");
			_item.IsExpanded = true;
		}
	}

	public sealed class ComboBoxExpand : IExpandCollapseProvider
	{
		readonly ComboBox _combo;

		public ComboBoxExpand(ComboBox combo) => _combo = combo;

		public ExpandCollapseState ExpandCollapseState =>
			_combo.IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

		public void Collapse()
		{
			RequireEnabled(_combo);
			_combo.IsDropDownOpen = false;
		}

		public void Expand()
		{
			RequireEnabled(_combo);
			_combo.IsDropDownOpen = true;
		}
	}

	/// <summary>Value of a combo box: the selected item's text; setting it picks the matching item (or types, when editable).</summary>
	public sealed class ComboBoxValue : IValueProvider
	{
		readonly ComboBox _combo;

		public ComboBoxValue(ComboBox combo) => _combo = combo;

		public bool IsReadOnly => !_combo.IsEditable;

		public string Value => _combo.Text ?? string.Empty;

		public void SetValue(string value)
		{
			RequireEnabled(_combo);
			if (_combo.IsEditable)
			{
				_combo.Text = value;
				return;
			}
			var items = _combo.Items;
			for (int i = 0; i < items.Count; i++)
			{
				var item = items[i];
				string text = item is ComboBoxItem container ? PeerText.Of(container.Content) : PeerText.Of(item);
				if (text == value)
				{
					_combo.SelectedIndex = i;
					return;
				}
			}
			throw new ArgumentException($"The combo box has no item \"{value}\".", nameof(value));
		}
	}

#if !GTK4_UWP || GTK4_UWP_WINUI2
	/// <summary>RangeValue of a number box: its value within Minimum and Maximum; the value is clamped as typed text is.</summary>
	public sealed class NumberBoxRange : IRangeValueProvider
	{
		readonly NumberBox _box;

		public NumberBoxRange(NumberBox box) => _box = box;

		public bool IsReadOnly => false;

		public double LargeChange => _box.LargeChange;

		public double Maximum => _box.Maximum;

		public double Minimum => _box.Minimum;

		public double SmallChange => _box.SmallChange;

		public double Value => _box.Value;

		public void SetValue(double value)
		{
			RequireEnabled(_box);
			_box.Value = value;
		}
	}
#endif

	public sealed class ScrollViewerScroll : IScrollProvider
	{
		const double NoScroll = -1;
		const double Line = 16;

		readonly ScrollViewer _viewer;

		public ScrollViewerScroll(ScrollViewer viewer) => _viewer = viewer;

		public double HorizontalScrollPercent => Percent(_viewer.HorizontalOffset, _viewer.ScrollableWidth);

		public double VerticalScrollPercent => Percent(_viewer.VerticalOffset, _viewer.ScrollableHeight);

		public double HorizontalViewSize => ViewSize(_viewer.ViewportWidth, _viewer.ExtentWidth);

		public double VerticalViewSize => ViewSize(_viewer.ViewportHeight, _viewer.ExtentHeight);

		public bool HorizontallyScrollable => _viewer.ScrollableWidth > 0;

		public bool VerticallyScrollable => _viewer.ScrollableHeight > 0;

		public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount)
		{
			RequireEnabled(_viewer);
			double? h = Target(horizontalAmount, _viewer.HorizontalOffset, _viewer.ViewportWidth, _viewer.ScrollableWidth,
				HorizontallyScrollable);
			double? v = Target(verticalAmount, _viewer.VerticalOffset, _viewer.ViewportHeight, _viewer.ScrollableHeight,
				VerticallyScrollable);
			_viewer.ChangeView(h, v, null, true);
		}

		public void SetScrollPercent(double horizontalPercent, double verticalPercent)
		{
			RequireEnabled(_viewer);
			_viewer.ChangeView(Offset(horizontalPercent, _viewer.ScrollableWidth, HorizontallyScrollable),
				Offset(verticalPercent, _viewer.ScrollableHeight, VerticallyScrollable), null, true);
		}

		static double Percent(double offset, double scrollable) => scrollable > 0 ? offset / scrollable * 100 : NoScroll;

		static double ViewSize(double viewport, double extent) => extent > 0 ? Math.Min(100, viewport / extent * 100) : 100;

		static double? Offset(double percent, double scrollable, bool scrollableAxis)
		{
			if (percent == NoScroll) return null;
			if (!scrollableAxis) throw new InvalidOperationException("The element cannot scroll on that axis.");
			if (percent < 0 || percent > 100) throw new ArgumentOutOfRangeException(nameof(percent));
			return percent / 100 * scrollable;
		}

		static double? Target(ScrollAmount amount, double offset, double viewport, double scrollable, bool scrollableAxis)
		{
			if (amount == ScrollAmount.NoAmount) return null;
			if (!scrollableAxis) throw new InvalidOperationException("The element cannot scroll on that axis.");
			double delta = amount switch
			{
				ScrollAmount.LargeDecrement => -viewport,
				ScrollAmount.SmallDecrement => -Line,
				ScrollAmount.LargeIncrement => viewport,
				_ => Line,
			};
			return Math.Max(0, Math.Min(scrollable, offset + delta));
		}
	}
}
