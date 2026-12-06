using System;
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation.Collections;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A bar of commands. The primary commands are shown in the bar, the secondary commands in an overflow menu opened
/// by the "more" button (or by <see cref="AppBar.IsOpen"/>). Primary commands that do not fit the width move to the
/// overflow menu (dynamic overflow, in CommandBar.DynamicOverflow.cs). The overflow presenter style and
/// template settings are not implemented.
/// </summary>
[Markup.ContentProperty(Name = "PrimaryCommands")]
public partial class CommandBar : AppBar
{
	readonly CommandVector _primary;
	readonly CommandVector _secondary;
	readonly WpfC.StackPanel _primaryPanel = new WpfC.StackPanel { Orientation = WpfC.Orientation.Horizontal };
	readonly WpfC.Button _overflowButton = new WpfC.Button
	{
		Content = "\u2026",
		BorderThickness = new Wpf.Thickness(0),
		Background = global::System.Windows.Media.Brushes.Transparent,
		MinWidth = 40,
		VerticalAlignment = Wpf.VerticalAlignment.Stretch,
	};
	readonly WpfC.Grid _layout = new WpfC.Grid();
	readonly OverflowFlyout _overflow;
	UIElement? _shownContent;

	public CommandBar()
	{
		_primary = new CommandVector(OnPrimaryInserted, OnPrimaryRemoved);
		_secondary = new CommandVector(OnSecondaryInserted, OnSecondaryRemoved);
		_overflow = new OverflowFlyout(this);
		_layout.ColumnDefinitions.Add(new WpfC.ColumnDefinition { Width = new Wpf.GridLength(1, Wpf.GridUnitType.Star) });
		_layout.ColumnDefinitions.Add(new WpfC.ColumnDefinition { Width = Wpf.GridLength.Auto });
		_layout.ColumnDefinitions.Add(new WpfC.ColumnDefinition { Width = Wpf.GridLength.Auto });
		WpfC.Grid.SetColumn(_primaryPanel, 1);
		WpfC.Grid.SetColumn(_overflowButton, 2);
		_layout.Children.Add(_primaryPanel);
		_layout.Children.Add(_overflowButton);
		_overflowButton.Click += (s, e) =>
		{
			if (IsOpen)
				IsOpen = false;
			else
				IsOpen = true;
		};
		((WpfC.ContentControl)Peer).Content = _layout;
		_overflow.Closed += (s, e) =>
		{
			// A dismissal by the user; closing through IsOpen has raised Closed already.
			if (!IsOpen)
				return;
			OnClosing(this);
			SetOpenFromState(false);
			OnClosed(this);
		};
		RefreshOverflowButton();
		HookDynamicOverflow();
	}

	public static DependencyProperty PrimaryCommandsProperty { get; } = DependencyProperty.Register(
		nameof(PrimaryCommands), typeof(IObservableVector<ICommandBarElement>), typeof(CommandBar),
		new PropertyMetadata(null!));

	public static DependencyProperty SecondaryCommandsProperty { get; } = DependencyProperty.Register(
		nameof(SecondaryCommands), typeof(IObservableVector<ICommandBarElement>), typeof(CommandBar),
		new PropertyMetadata(null!));

	public static DependencyProperty DefaultLabelPositionProperty { get; } = DependencyProperty.Register(
		nameof(DefaultLabelPosition), typeof(CommandBarDefaultLabelPosition), typeof(CommandBar),
		new PropertyMetadata(CommandBarDefaultLabelPosition.Bottom));

	public static DependencyProperty OverflowButtonVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(OverflowButtonVisibility), typeof(CommandBarOverflowButtonVisibility), typeof(CommandBar),
		new PropertyMetadata(CommandBarOverflowButtonVisibility.Auto));

	public static DependencyProperty IsDynamicOverflowEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsDynamicOverflowEnabled), typeof(bool), typeof(CommandBar), new PropertyMetadata(true));

	public IObservableVector<ICommandBarElement> PrimaryCommands => _primary;

	public IObservableVector<ICommandBarElement> SecondaryCommands => _secondary;

	public CommandBarDefaultLabelPosition DefaultLabelPosition
	{
		get => (CommandBarDefaultLabelPosition)GetValue(DefaultLabelPositionProperty);
		set => SetValue(DefaultLabelPositionProperty, value);
	}

	public CommandBarOverflowButtonVisibility OverflowButtonVisibility
	{
		get => (CommandBarOverflowButtonVisibility)GetValue(OverflowButtonVisibilityProperty);
		set => SetValue(OverflowButtonVisibilityProperty, value);
	}

	/// <summary>Whether primary commands that do not fit move to the overflow menu; see <see cref="DynamicOverflowItemsChanging"/>.</summary>
	public bool IsDynamicOverflowEnabled
	{
		get => (bool)GetValue(IsDynamicOverflowEnabledProperty);
		set => SetValue(IsDynamicOverflowEnabledProperty, value);
	}

	/// <summary>The overflow button (tests).</summary>
	internal WpfC.Button OverflowButtonPeer => _overflowButton;

	/// <summary>The flyout that shows the secondary commands (tests).</summary>
	internal FlyoutBase OverflowMenu => _overflow;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ContentProperty)
			PlaceContent();
		else if (dp == DefaultLabelPositionProperty)
		{
			foreach (var element in _primary)
				ApplyBarState(element);
		}
		else if (dp == IsDynamicOverflowEnabledProperty || dp == WidthProperty || dp == MaxWidthProperty)
			UpdateDynamicOverflow();
		else if (dp == OverflowButtonVisibilityProperty)
			RefreshOverflowButton();
	}

	// The user's Content goes to the left of the commands; the base put it straight into the peer.
	void PlaceContent()
	{
		var peer = (WpfC.ContentControl)Peer;
		if (_shownContent != null)
			_layout.Children.Remove(_shownContent.Peer);
		_shownContent = Content as UIElement;
		peer.Content = null;
		if (_shownContent != null)
			_layout.Children.Insert(0, _shownContent.Peer);
		else if (Content != null)
		{
			var text = new WpfC.TextBlock { Text = Content.ToString() ?? string.Empty, VerticalAlignment = Wpf.VerticalAlignment.Center };
			_layout.Children.Insert(0, text);
		}
		peer.Content = _layout;
	}

	internal override void Expand()
	{
		var xamlRoot = XamlRoot;
		if (xamlRoot == null || _secondary.Count == 0)
			return;
		_overflow.ShowAt(this, new FlyoutShowOptions
		{
			Placement = FlyoutPlacementMode.BottomEdgeAlignedRight,
		});
	}

	internal override void Collapse() => _overflow.Hide();

	void RefreshOverflowButton()
	{
		bool visible = OverflowButtonVisibility switch
		{
			CommandBarOverflowButtonVisibility.Visible => true,
			CommandBarOverflowButtonVisibility.Collapsed => false,
			_ => _secondary.Count > 0 || _dynamic.Count > 0,
		};
		_overflowButton.Visibility = visible ? Wpf.Visibility.Visible : Wpf.Visibility.Collapsed;
		_commandBarTemplateSettings.EffectiveOverflowButtonVisibility = visible ? Visibility.Visible : Visibility.Collapsed;
	}

	void ApplyBarState(ICommandBarElement element)
	{
		if (AppBarCommandRef.Of(element) is { } button)
		{
			button.BarLabelPosition = DefaultLabelPosition;
			button.Rebuild();
		}
	}

	void OnPrimaryInserted(int index, ICommandBarElement element)
	{
		if (element is not UIElement ui)
			throw new ArgumentException("A command must be an element.", nameof(element));
		ApplyBarState(element);
		if (AppBarCommandRef.Of(element) is { } b)
			b.SetInOverflow(false);
		else if (element is AppBarSeparator s)
			s.SetInOverflow(false);
		_primaryPanel.Children.Insert(PanelIndexOf(element), ui.Peer);
		if (ui is FrameworkElement fe)
			fe.SetParentCore(this);
	}

	void OnPrimaryRemoved(int index, ICommandBarElement element)
	{
		if (_dynamic.Remove(element))
		{
			_dynamicWidths.Remove(element);
			SetInOverflowState(element, false);
			RefreshOverflowButton();
		}
		if (element is UIElement ui)
		{
			_primaryPanel.Children.Remove(ui.Peer);
			if (ui is FrameworkElement fe)
				fe.SetParentCore(null);
		}
	}

	void OnSecondaryInserted(int index, ICommandBarElement element)
	{
		if (element is not UIElement ui)
			throw new ArgumentException("A command must be an element.", nameof(element));
		if (AppBarCommandRef.Of(element) is { } b)
		{
			b.SetInOverflow(true);
			b.AddClick(OnSecondaryClick);
		}
		else if (element is AppBarSeparator s)
			s.SetInOverflow(true);
		if (ui is FrameworkElement fe)
			fe.SetParentCore(this);
		RefreshOverflowButton();
	}

	void OnSecondaryRemoved(int index, ICommandBarElement element)
	{
		if (AppBarCommandRef.Of(element) is { } b)
			b.RemoveClick(OnSecondaryClick);
		if (element is FrameworkElement fe)
			fe.SetParentCore(null);
		RefreshOverflowButton();
	}

	void OnSecondaryClick(object sender, RoutedEventArgs e) => IsOpen = false;

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren
	{
		get
		{
			foreach (var element in _primary)
				if (element is DependencyObject d)
					yield return d;
			foreach (var element in _secondary)
				if (element is DependencyObject d)
					yield return d;
			if (Content is UIElement content)
				yield return content;
		}
	}

	/// <summary>The overflow menu: the secondary commands in a card, shown below the bar's right edge.</summary>
	sealed class OverflowFlyout : FlyoutBase
	{
		readonly CommandBar _owner;

		public OverflowFlyout(CommandBar owner)
		{
			_owner = owner;
		}

		protected override Control CreatePresenter()
		{
			var presenter = new CommandBarOverflowPresenter();
			if (_owner.CommandBarOverflowPresenterStyle != null)
				presenter.Style = _owner.CommandBarOverflowPresenterStyle;
			foreach (var element in _owner.OverflowElements())
				if (element is UIElement ui)
				{
					if (AppBarCommandRef.Of(element) is { } button)
						button.Rebuild();
					presenter.Items.Add(ui);
				}
			return presenter;
		}

		internal override void OnPresenterClosed()
		{
			if (Presenter is CommandBarOverflowPresenter presenter)
				presenter.Items.Clear();
			// The panel gave up its children: they belong to the bar again.
			foreach (var element in _owner.OverflowElements())
				(element as FrameworkElement)?.SetParentCore(_owner);
		}
	}

	sealed class CommandVector : Collection<ICommandBarElement>, IObservableVector<ICommandBarElement>
	{
		readonly Action<int, ICommandBarElement> _inserted;
		readonly Action<int, ICommandBarElement> _removed;

		public CommandVector(Action<int, ICommandBarElement> inserted, Action<int, ICommandBarElement> removed)
		{
			_inserted = inserted;
			_removed = removed;
		}

		public event VectorChangedEventHandler<ICommandBarElement>? VectorChanged;

		protected override void InsertItem(int index, ICommandBarElement item)
		{
			if (item == null) throw new ArgumentNullException(nameof(item));
			base.InsertItem(index, item);
			_inserted(index, item);
			Raise(CollectionChange.ItemInserted, index);
		}

		protected override void RemoveItem(int index)
		{
			var item = this[index];
			base.RemoveItem(index);
			_removed(index, item);
			Raise(CollectionChange.ItemRemoved, index);
		}

		protected override void SetItem(int index, ICommandBarElement item)
		{
			RemoveItem(index);
			InsertItem(index, item);
		}

		protected override void ClearItems()
		{
			for (int i = Count - 1; i >= 0; i--)
				RemoveItem(i);
		}

		void Raise(CollectionChange change, int index) =>
			VectorChanged?.Invoke(this, new Change(change, (uint)index));

		sealed class Change : IVectorChangedEventArgs
		{
			public Change(CollectionChange change, uint index)
			{
				CollectionChange = change;
				Index = index;
			}

			public CollectionChange CollectionChange { get; }

			public uint Index { get; }
		}
	}
}
