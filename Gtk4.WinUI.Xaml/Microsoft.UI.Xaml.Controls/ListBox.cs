using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

public enum SelectionMode
{
	Single = 0,
	Multiple = 1,
	Extended = 2,
}

/// <summary>
/// A scrolling list of selectable <see cref="ListBoxItem"/> containers. <see cref="SelectionMode"/> picks the
/// gesture: Single selects the tapped item, Multiple toggles it, Extended extends with Shift and toggles with Ctrl.
/// With <see cref="SingleSelectionFollowsFocus"/> (the default) the arrow keys select in Single mode. Like the other
/// item controls it has no virtualisation.
/// </summary>
public class ListBox : Selector
{
	readonly SelectedList _selectedItems;
	int _anchor = -1;
	int _focusIndex = -1;

	public ListBox()
	{
		_selectedItems = new SelectedList(this);
		var scroll = (WpfC.ScrollViewer)Peer;
		scroll.HorizontalScrollBarVisibility = WpfC.ScrollBarVisibility.Auto;
		scroll.VerticalScrollBarVisibility = WpfC.ScrollBarVisibility.Auto;
	}

	public static DependencyProperty SelectionModeProperty { get; } = DependencyProperty.Register(
		nameof(SelectionMode), typeof(SelectionMode), typeof(ListBox),
		new PropertyMetadata(SelectionMode.Single, OnSelectionModeChanged));

	public static DependencyProperty SingleSelectionFollowsFocusProperty { get; } = DependencyProperty.Register(
		nameof(SingleSelectionFollowsFocus), typeof(bool), typeof(ListBox), new PropertyMetadata(true));

	public SelectionMode SelectionMode
	{
		get => (SelectionMode)GetValue(SelectionModeProperty);
		set => SetValue(SelectionModeProperty, value);
	}

	/// <summary>In Single mode, moving the keyboard focus with the arrow keys also selects the item.</summary>
	public bool SingleSelectionFollowsFocus
	{
		get => (bool)GetValue(SingleSelectionFollowsFocusProperty);
		set => SetValue(SingleSelectionFollowsFocusProperty, value);
	}

	/// <summary>The selected items in item order; adding or removing here changes the selection.</summary>
	public IList<object> SelectedItems => _selectedItems;

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.ScrollViewer();

	internal override bool AllowsMultipleSelection => SelectionMode != SelectionMode.Single;

	protected override bool IsItemItsOwnContainerOverride(object item) => item is ListBoxItem;

	protected override DependencyObject GetContainerForItemOverride() => new ListBoxItem();

	public void SelectAll()
	{
		if (AllowsMultipleSelection)
			SetSelection(Enumerable.Range(0, Items.Count));
	}

	public void ScrollIntoView(object item)
	{
		if (item == null || ContainerFromItem(item) is not UIElement container)
			return;
		if (TryScrollTo(container))
			return;
		if (Peer.IsLoaded)
			return;
		void OnLoaded(object? s, Wpf.RoutedEventArgs e)
		{
			Peer.Loaded -= OnLoaded;
			Peer.Dispatcher.BeginInvoke(
				new Action(() => TryScrollTo(container)), Wpf.Threading.DispatcherPriority.ApplicationIdle);
		}
		Peer.Loaded += OnLoaded;
	}

	bool TryScrollTo(UIElement container)
	{
		var scroll = (WpfC.ScrollViewer)Peer;
		if (!container.Peer.IsLoaded || !Presenter.Peer.IsLoaded
			|| !container.Peer.Widget.ComputeBounds(Presenter.Peer.Widget, out var bounds))
			return false;
		double Target(double start, double size, double offset, double viewport) =>
			start < offset ? start : start + size > offset + viewport ? start + size - viewport : offset;
		scroll.ScrollToVerticalOffset(Target(bounds.Y, bounds.Height, scroll.VerticalOffset, scroll.ViewportHeight));
		scroll.ScrollToHorizontalOffset(Target(bounds.X, bounds.Width, scroll.HorizontalOffset, scroll.ViewportWidth));
		return true;
	}

	internal override void OnContainerAdded(DependencyObject container, object item, int index)
	{
		base.OnContainerAdded(container, item, index);
		((UIElement)container).Tapped += OnContainerTapped;
	}

	protected override void ClearContainerForItemOverride(DependencyObject element, object item)
	{
		((UIElement)element).Tapped -= OnContainerTapped;
		base.ClearContainerForItemOverride(element, item);
	}

	void OnContainerTapped(object sender, TappedRoutedEventArgs e)
	{
		var modifiers = WpfInput.Keyboard.Modifiers;
		HandleContainerTap((DependencyObject)sender,
			(modifiers & WpfInput.ModifierKeys.Control) != 0, (modifiers & WpfInput.ModifierKeys.Shift) != 0);
	}

	/// <summary>The selection change a tap on <paramref name="container"/> makes in the current mode.</summary>
	internal void HandleContainerTap(DependencyObject container, bool control, bool shift)
	{
		int index = IndexFromContainer(container);
		if (index < 0)
			return;
		_focusIndex = index;
		var selected = SelectedIndexes;
		switch (SelectionMode)
		{
			case SelectionMode.Single:
				SetSelection(new[] { index });
				_anchor = index;
				break;
			case SelectionMode.Multiple:
				SetSelection(Toggle(selected, index));
				_anchor = index;
				break;
			default:
				if (shift && _anchor >= 0)
					SetSelection(Enumerable.Range(Math.Min(_anchor, index), Math.Abs(index - _anchor) + 1));
				else if (control)
				{
					SetSelection(Toggle(selected, index));
					_anchor = index;
				}
				else
				{
					SetSelection(new[] { index });
					_anchor = index;
				}
				break;
		}
	}

	static IEnumerable<int> Toggle(IReadOnlyList<int> selected, int index) =>
		selected.Contains(index) ? selected.Where(i => i != index) : selected.Concat(new[] { index });

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled)
			return;
		var modifiers = WpfInput.Keyboard.Modifiers;
		e.Handled = HandleKey(
			e.Key, (modifiers & WpfInput.ModifierKeys.Control) != 0, (modifiers & WpfInput.ModifierKeys.Shift) != 0);
	}

	/// <summary>Arrows, Home, End, Page keys and Space; false when the key is not one of them.</summary>
	internal bool HandleKey(VirtualKey key, bool ctrl, bool shift)
	{
		int count = Items.Count;
		if (count == 0)
			return false;
		int current = _focusIndex >= 0 ? _focusIndex : _anchor >= 0 ? _anchor : SelectedIndexes.Count > 0 ? SelectedIndexes[0] : -1;
		int target;
		switch (key)
		{
			case VirtualKey.Down: target = current < 0 ? 0 : current + 1; break;
			case VirtualKey.Up: target = current < 0 ? 0 : current - 1; break;
			case VirtualKey.Home: target = 0; break;
			case VirtualKey.End: target = count - 1; break;
			case VirtualKey.PageDown: target = current + 10; break;
			case VirtualKey.PageUp: target = current - 10; break;
			case VirtualKey.A when ctrl && AllowsMultipleSelection:
				SelectAll();
				return true;
			case VirtualKey.Space when current >= 0:
				Activate(current, ctrl);
				return true;
			default:
				return false;
		}
		target = Math.Max(0, Math.Min(count - 1, target));
		_focusIndex = target;
		switch (SelectionMode)
		{
			case SelectionMode.Single when SingleSelectionFollowsFocus:
				SetSelection(new[] { target });
				_anchor = target;
				break;
			case SelectionMode.Extended:
				if (shift)
				{
					if (_anchor < 0)
						_anchor = current >= 0 ? current : target;
					SetSelection(Enumerable.Range(Math.Min(_anchor, target), Math.Abs(target - _anchor) + 1));
				}
				else if (!ctrl)
				{
					SetSelection(new[] { target });
					_anchor = target;
				}
				break;
		}
		ScrollIntoView(Items[target]);
		return true;
	}

	void Activate(int index, bool ctrl)
	{
		if (SelectionMode == SelectionMode.Multiple || SelectionMode == SelectionMode.Extended && ctrl)
			SetSelection(Toggle(SelectedIndexes, index));
		else
			SetSelection(new[] { index });
		_anchor = index;
	}

	static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (ListBox)d;
		if ((SelectionMode)e.NewValue == SelectionMode.Single && owner.SelectedIndexes.Count > 1)
			owner.SetSelection(owner.SelectedIndexes.Take(1).ToList());
		owner._anchor = -1;
		foreach (var container in owner.Containers)
			if (container is SelectorItem item)
				item.RefreshVisualState(false);
	}

	sealed class SelectedList : IList<object>
	{
		readonly ListBox _owner;

		public SelectedList(ListBox owner)
		{
			_owner = owner;
		}

		IEnumerable<object> Current => _owner.SelectedIndexes.Select(i => _owner.Items[i]);

		public int Count => _owner.SelectedIndexes.Count;

		public bool IsReadOnly => false;

		public object this[int index]
		{
			get => _owner.Items[_owner.SelectedIndexes[index]];
			set => throw new NotSupportedException();
		}

		public void Add(object item)
		{
			int at = _owner.Items.IndexOf(item);
			if (at < 0)
				return;
			_owner.SetSelection(_owner.AllowsMultipleSelection
				? _owner.SelectedIndexes.Concat(new[] { at })
				: new[] { at });
		}

		public bool Remove(object item)
		{
			int at = _owner.Items.IndexOf(item);
			if (at < 0 || !_owner.SelectedIndexes.Contains(at))
				return false;
			_owner.SetSelection(_owner.SelectedIndexes.Where(i => i != at));
			return true;
		}

		public void Clear() => _owner.SetSelection(Array.Empty<int>());

		public bool Contains(object item) => Current.Contains(item);

		public int IndexOf(object item) => Current.ToList().IndexOf(item);

		public void CopyTo(object[] array, int arrayIndex) => Current.ToList().CopyTo(array, arrayIndex);

		public void Insert(int index, object item) => Add(item);

		public void RemoveAt(int index) => Remove(this[index]);

		public IEnumerator<object> GetEnumerator() => Current.ToList().GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}
}

/// <summary>A row of a <see cref="ListBox"/>; the Fluent default style comes with the theme resources.</summary>
public class ListBoxItem : SelectorItem
{
	public ListBoxItem()
	{
		RefreshStyle();
	}
}
