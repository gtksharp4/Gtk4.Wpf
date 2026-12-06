using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// One top-level menu of a <see cref="MenuBar"/>: a title that opens a MenuFlyout of its Items. Access keys are not
/// implemented.
/// </summary>
[Markup.ContentProperty(Name = "Items")]
public class MenuBarItem : Control
{
	readonly MenuFlyout _flyout = new MenuBarItemFlyout { Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft };
	readonly Border _frame = new Border
	{
		CornerRadius = new CornerRadius(4), Padding = new Thickness(12, 0, 12, 0), MinHeight = 32,
		Margin = new Thickness(2, 2, 2, 2), Background = FluentBrush.Transparent,
	};
	readonly TextBlock _title = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
	bool _hover;
	bool _highlight;

	public MenuBarItem()
	{
		_frame.Child = _title;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _frame);
		_frame.PointerEntered += (s, e) => { _hover = true; UpdateVisual(); };
		_frame.PointerExited += (s, e) => { _hover = false; UpdateVisual(); };
		_frame.Tapped += (s, e) =>
		{
			e.Handled = true;
			if (IsEnabled)
				Owner?.OnItemTapped(this);
		};
		_flyout.Closed += (s, e) => Owner?.OnFlyoutClosed(this);
		UpdateVisual();
	}

	public static DependencyProperty ItemsProperty { get; } = DependencyProperty.Register(
		nameof(Items), typeof(IList<MenuFlyoutItemBase>), typeof(MenuBarItem), new PropertyMetadata(null!));

	public static DependencyProperty TitleProperty { get; } = DependencyProperty.Register(
		nameof(Title), typeof(string), typeof(MenuBarItem), new PropertyMetadata(string.Empty));

	public IList<MenuFlyoutItemBase> Items => _flyout.Items;

	public string Title
	{
		get => (string)GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	internal MenuBar? Owner { get; set; }

	internal MenuFlyout Flyout => _flyout;

	internal UIElement TitleElement => _frame;

	internal bool IsMenuOpen => _flyout.IsOpen;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _frame };

	internal override void OnActualThemeChangedCore(ElementTheme theme) => UpdateVisual();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == TitleProperty)
			_title.Text = (string?)value ?? string.Empty;
		else if (dp == IsEnabledProperty)
			UpdateVisual();
	}

	/// <summary>Shows the title as the current one of the menu mode (or the open one).</summary>
	internal void SetHighlight(bool on)
	{
		_highlight = on;
		UpdateVisual();
	}

	internal void Open() => _flyout.ShowAt(this);

	internal void Close()
	{
		if (_flyout.IsOpen)
			_flyout.Hide();
	}

	void UpdateVisual()
	{
		_frame.Background = _highlight || _hover || IsMenuOpen
			? FluentBrush.Get(this, "SubtleFillColorSecondaryBrush") : FluentBrush.Transparent;
		_frame.Opacity = IsEnabled ? 1 : 0.4;
	}
}

/// <summary>
/// A row of menus. A tap on a title opens its menu. Pressing and releasing Alt (with nothing else in between) enters
/// the menu mode with the first menu current; then Left/Right move between the menus (switching an open menu), Down,
/// Enter and Space open the current one, and Escape closes the open menu and then leaves the menu mode. Keys inside an
/// open menu are not handled here (menu item navigation is not implemented), and hovering another title does not
/// switch an open menu because the open menu's overlay captures the pointer.
/// </summary>
[Markup.ContentProperty(Name = "Items")]
public class MenuBar : Control
{
	readonly StackPanel _row = new StackPanel { Orientation = Orientation.Horizontal };
	readonly NotifyingList<MenuBarItem> _items;
	readonly List<MenuBarItem> _known = new List<MenuBarItem>();
	Window? _window;
	bool _active;
	bool _altPending;
	bool _switching;
	int _index = -1;

	public MenuBar()
	{
		_items = new NotifyingList<MenuBarItem>(SyncItems);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _row);
		HorizontalAlignment = HorizontalAlignment.Stretch;
		Loaded += (s, e) => Hook();
		Unloaded += (s, e) => Unhook();
	}

	public static DependencyProperty ItemsProperty { get; } = DependencyProperty.Register(
		nameof(Items), typeof(IList<MenuBarItem>), typeof(MenuBar), new PropertyMetadata(null!));

	public IList<MenuBarItem> Items => _items;

	/// <summary>Whether the menu mode (Alt) is on.</summary>
	internal bool IsActive => _active;

	/// <summary>The current title in the menu mode, or -1.</summary>
	internal int CurrentIndex => _active ? _index : -1;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _row };

	void SyncItems()
	{
		foreach (var gone in _known)
		{
			gone.Owner = null;
			gone.SetHighlight(false);
		}
		_known.Clear();
		_row.Children.Clear();
		foreach (var item in _items)
		{
			item.Owner = this;
			_known.Add(item);
			_row.Children.Add(item);
		}
		if (_index >= _known.Count)
			_index = _known.Count - 1;
		if (_known.Count == 0)
			Deactivate();
	}

	// Window keys ----------------------------------------------------------------------------------------------

	void Hook()
	{
		Unhook();
		_window = XamlRoot?.Window;
		if (_window == null)
			return;
		_window.Peer.PreviewKeyDown += OnWindowKeyDown;
		_window.Peer.PreviewKeyUp += OnWindowKeyUp;
	}

	void Unhook()
	{
		if (_window == null)
			return;
		_window.Peer.PreviewKeyDown -= OnWindowKeyDown;
		_window.Peer.PreviewKeyUp -= OnWindowKeyUp;
		_window = null;
	}

	static bool IsAlt(WpfInput.Key key) => key == WpfInput.Key.LeftAlt || key == WpfInput.Key.RightAlt;

	void OnWindowKeyDown(object sender, WpfInput.KeyEventArgs e)
	{
		var key = e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key;
		if (IsAlt(key))
		{
			_altPending = true;
			return;
		}
		_altPending = false;
		if (!_active || _known.Count == 0 || !IsEnabled)
			return;
		bool open = _known[_index].IsMenuOpen;
		switch (key)
		{
			case WpfInput.Key.Right:
				Move(1);
				e.Handled = true;
				break;
			case WpfInput.Key.Left:
				Move(-1);
				e.Handled = true;
				break;
			case WpfInput.Key.Down when !open:
			case WpfInput.Key.Enter when !open:
			case WpfInput.Key.Space when !open:
				OpenCurrent();
				e.Handled = true;
				break;
			case WpfInput.Key.Escape:
				if (open)
					CloseOpen();
				else
					Deactivate();
				e.Handled = true;
				break;
		}
	}

	void OnWindowKeyUp(object sender, WpfInput.KeyEventArgs e)
	{
		var key = e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key;
		if (!IsAlt(key) || !_altPending)
			return;
		_altPending = false;
		if (_known.Count == 0 || !IsEnabled)
			return;
		if (_active)
			Deactivate();
		else
			Activate(0);
	}

	// Menu mode ------------------------------------------------------------------------------------------------

	void Activate(int index)
	{
		_active = true;
		SetCurrent(index);
	}

	void Deactivate()
	{
		_active = false;
		CloseOpen();
		foreach (var item in _known)
			item.SetHighlight(false);
		_index = -1;
	}

	void SetCurrent(int index)
	{
		_index = index;
		for (int i = 0; i < _known.Count; i++)
			_known[i].SetHighlight(_active && i == index);
	}

	void Move(int step)
	{
		bool reopen = _known[_index].IsMenuOpen;
		int next = (_index + step + _known.Count) % _known.Count;
		if (reopen)
			CloseOpen();
		SetCurrent(next);
		if (reopen)
			OpenCurrent();
	}

	void OpenCurrent()
	{
		if (_index < 0 || _index >= _known.Count)
			return;
		_known[_index].Open();
	}

	void CloseOpen()
	{
		_switching = true;
		try
		{
			foreach (var item in _known)
				item.Close();
		}
		finally
		{
			_switching = false;
		}
	}

	internal void OnItemTapped(MenuBarItem item)
	{
		int index = _known.IndexOf(item);
		if (index < 0)
			return;
		bool wasOpen = item.IsMenuOpen;
		CloseOpen();
		_active = true;
		SetCurrent(index);
		if (!wasOpen)
			OpenCurrent();
	}

	internal void OnFlyoutClosed(MenuBarItem item)
	{
		// Closed from outside (a press elsewhere, an item invoked): the menu mode ends with it.
		if (!_switching && _active && _known.IndexOf(item) == _index)
			Deactivate();
	}
}
