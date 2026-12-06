using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The container of a <see cref="FlipView"/>: one page.</summary>
public class FlipViewItem : SelectorItem
{
	public FlipViewItem()
	{
		RefreshStyle();
	}
}

/// <summary>
/// Shows one item at a time. The selection is always one item while the control has items (the first one is selected
/// when the items arrive; removing the selected item selects its neighbour); only the selected container is visible,
/// and the previous/next buttons (shown while there is a page to go to, at the sides, or at the top and bottom when
/// the <see cref="ItemsPanel"/> is a vertical StackPanel or ItemsStackPanel) and the arrow keys step through the
/// items. The default items panel is a Grid that stacks the pages. Pages do not slide:
/// <see cref="UseTouchAnimationsForAllNavigation"/> is stored only, and the buttons are shown whenever there is a
/// page to go to (WinUI shows them only while the pointer is over the control).
/// </summary>
public class FlipView : Selector
{
	readonly Grid _root = new Grid();
	readonly Button _previous = new Button { Content = "‹", Padding = new Thickness(6, 12, 6, 12), IsTabStop = false };
	readonly Button _next = new Button { Content = "›", Padding = new Thickness(6, 12, 6, 12), IsTabStop = false };
	int _lastIndex;

	public FlipView()
	{
		_previous.Click += (s, e) => Step(-1);
		_next.Click += (s, e) => Step(1);
		_previous.Visibility = Visibility.Collapsed;
		_next.Visibility = Visibility.Collapsed;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		_root.Children.Add(Presenter);
		_root.Children.Add(_previous);
		_root.Children.Add(_next);
		SizeChanged += (s, e) => FitPages();
		SelectionChanged += (s, e) =>
		{
			if (SelectedIndexes.Count > 0)
				_lastIndex = SelectedIndexes[0];
			UpdatePages();
		};
	}

	public static DependencyProperty UseTouchAnimationsForAllNavigationProperty { get; } = DependencyProperty.Register(
		nameof(UseTouchAnimationsForAllNavigation), typeof(bool), typeof(FlipView), new PropertyMetadata(true));

	/// <summary>Stored only: pages do not slide.</summary>
	public bool UseTouchAnimationsForAllNavigation
	{
		get => (bool)GetValue(UseTouchAnimationsForAllNavigationProperty);
		set => SetValue(UseTouchAnimationsForAllNavigationProperty, value);
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override Panel CreateDefaultPanel() => new Grid();

	protected override bool IsItemItsOwnContainerOverride(object item) => item is FlipViewItem;

	protected override DependencyObject GetContainerForItemOverride() => new FlipViewItem();

	internal override void OnContainerAdded(DependencyObject container, object item, int index)
	{
		base.OnContainerAdded(container, item, index);
		if (container is UIElement element)
		{
			element.Visibility = SelectedIndexes.Contains(index) ? Visibility.Visible : Visibility.Collapsed;
			Fit(element);
		}
	}

	internal override void OnItemsSynchronized(global::Windows.Foundation.Collections.IVectorChangedEventArgs e)
	{
		base.OnItemsSynchronized(e);
		if (Items.Count > 0 && SelectedIndexes.Count == 0)
			SetSelection(new[] { Math.Min(_lastIndex, Items.Count - 1) });
		else if (Items.Count == 0)
			_lastIndex = 0;
		UpdatePages();
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ItemsPanelProperty)
			Peer.Dispatcher.BeginInvoke(new Action(UpdatePages), global::System.Windows.Threading.DispatcherPriority.Normal);
	}

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled)
			return;
		int step = e.Key switch
		{
			VirtualKey.Left or VirtualKey.Up => -1,
			VirtualKey.Right or VirtualKey.Down => 1,
			_ => 0,
		};
		if (step != 0 && Step(step))
			e.Handled = true;
	}

	// The items presenter stacks its panel at its natural height: a page takes the height of the control as a minimum.
	void FitPages()
	{
		foreach (var container in Containers)
			if (container is UIElement element)
				Fit(element);
	}

	void Fit(UIElement element)
	{
		if (element is FrameworkElement page && !IsVertical)
			page.MinHeight = ActualHeight;
	}

	bool Step(int delta)
	{
		int target = SelectedIndex + delta;
		if (SelectedIndex < 0 || target < 0 || target >= Items.Count)
			return false;
		SelectedIndex = target;
		return true;
	}

	bool IsVertical => ItemsPanelRoot switch
	{
		StackPanel stack => stack.Orientation == Orientation.Vertical,
		ItemsStackPanel stack => stack.Orientation == Orientation.Vertical,
		_ => false,
	};

	void UpdatePages()
	{
		int selected = SelectedIndexes.Count > 0 ? SelectedIndexes[0] : -1;
		for (int i = 0; i < Containers.Count; i++)
			if (Containers[i] is UIElement element)
				element.Visibility = i == selected ? Visibility.Visible : Visibility.Collapsed;
		bool vertical = IsVertical;
		_previous.Content = vertical ? "⌃" : "‹";
		_next.Content = vertical ? "⌄" : "›";
		_previous.HorizontalAlignment = vertical ? HorizontalAlignment.Center : HorizontalAlignment.Left;
		_previous.VerticalAlignment = vertical ? VerticalAlignment.Top : VerticalAlignment.Center;
		_next.HorizontalAlignment = vertical ? HorizontalAlignment.Center : HorizontalAlignment.Right;
		_next.VerticalAlignment = vertical ? VerticalAlignment.Bottom : VerticalAlignment.Center;
		_previous.Visibility = selected > 0 ? Visibility.Visible : Visibility.Collapsed;
		_next.Visibility = selected >= 0 && selected < Items.Count - 1 ? Visibility.Visible : Visibility.Collapsed;
	}
}
