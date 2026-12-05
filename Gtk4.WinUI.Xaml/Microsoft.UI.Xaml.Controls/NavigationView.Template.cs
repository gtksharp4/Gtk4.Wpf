using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The built-in look of the NavigationView: a Grid/Border/StackPanel composite re-laid out from the pane state.</summary>
public partial class NavigationView
{
	enum PaneVisual
	{
		Hidden,
		Strip,
		Full,
		Overlay,
		Top,
	}

	readonly Grid _rootGrid = new Grid();
	readonly Border _paneBorder = new Border();
	readonly Grid _leftPane = new Grid();
	readonly Grid _topPane = new Grid();
	readonly StackPanel _buttonBar = new StackPanel();
	readonly Button _backButton = new Button { Content = "\u2190", MinWidth = 40, Height = 40 };
	readonly Button _toggleButton = new Button { Content = "\u2630", MinWidth = 40, Height = 40 };
	readonly Border _leftButtonHost = new Border();
	readonly Border _topButtonHost = new Border();
	readonly Border _minimalBarHost = new Border();
	readonly StackPanel _titleStack = new StackPanel();
	readonly TextBlock _paneTitleText = new TextBlock
	{
		Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, FontSize = 14,
		FontWeight = new FontWeight(600), Visibility = Visibility.Collapsed,
	};
	readonly ContentPresenter _paneHeaderPresenter = new ContentPresenter();
	readonly ContentPresenter _paneCustomPresenter = new ContentPresenter();
	readonly ContentPresenter _paneFooterPresenter = new ContentPresenter();
	readonly ScrollViewer _menuScroll = new ScrollViewer();
	readonly Border _leftMenuHost = new Border();
	readonly Border _topMenuHost = new Border { VerticalAlignment = VerticalAlignment.Center };
	readonly Border _leftFooterHost = new Border();
	readonly Border _topFooterHost = new Border();
	readonly StackPanel _menuPanel = new StackPanel();
	readonly StackPanel _footerPanel = new StackPanel();
	readonly Grid _contentArea = new Grid();
	readonly Border _contentHost = new Border();
	readonly Border _headerHost = new Border { Visibility = Visibility.Collapsed };
	readonly TextBlock _headerText = new TextBlock
	{
		FontSize = 28, FontWeight = new FontWeight(600), Margin = new Thickness(24, 8, 24, 8),
	};
	readonly Border _overlayHost = new Border();
	readonly ContentPresenter _contentPresenter = new ContentPresenter
	{
		HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch,
	};
	readonly ColumnDefinition _paneColumn = new ColumnDefinition { Width = new GridLength(0) };
	readonly RowDefinition _topRow = new RowDefinition { Height = GridLength.Auto };
	bool _templateBuilt;
	PaneVisual _visual = PaneVisual.Hidden;

	/// <summary>The pane is open over the content (Compact or Minimal display mode), not beside it.</summary>
	internal bool IsPaneOverlay => _visual == PaneVisual.Overlay;

	/// <summary>The layout the pane takes now, for tests: the pane state and the width of the pane column.</summary>
	internal string PaneState => _visual.ToString();

	internal double PaneColumnWidth => _paneColumn.Width.Value;

	internal Border HeaderHost => _headerHost;

	internal Button BackButton => _backButton;

	internal Button ToggleButton => _toggleButton;

	internal StackPanel MenuPanel => _menuPanel;

	internal StackPanel FooterPanel => _footerPanel;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _rootGrid };

	internal override void PresentContent(object? content)
	{
		_contentPresenter.ContentTemplate = ContentTemplate;
		_contentPresenter.ContentTemplateSelector = ContentTemplateSelector;
		_contentPresenter.Content = content!;
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme)
	{
		if (_templateBuilt)
			UpdateTemplate();
	}

	void BuildTemplate()
	{
		_rootGrid.ColumnDefinitions.Add(_paneColumn);
		_rootGrid.ColumnDefinitions.Add(new ColumnDefinition());
		_rootGrid.RowDefinitions.Add(_topRow);
		_rootGrid.RowDefinitions.Add(new RowDefinition());

		_buttonBar.Children.Add(_backButton);
		_buttonBar.Children.Add(_toggleButton);
		_backButton.Click += (s, e) =>
		{
			if (IsBackEnabled)
				_backRequested?.Invoke(this, new NavigationViewBackRequestedEventArgs());
		};
		_toggleButton.Click += (s, e) => IsPaneOpen = !IsPaneOpen;

		foreach (var height in new[] { GridLength.Auto, GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star),
			GridLength.Auto, GridLength.Auto })
			_leftPane.RowDefinitions.Add(new RowDefinition { Height = height });
		_titleStack.Children.Add(_paneTitleText);
		_titleStack.Children.Add(_paneHeaderPresenter);
		_menuScroll.Content = _leftMenuHost;
		_menuScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
		_menuScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
		Grid.SetRow(_titleStack, 1);
		Grid.SetRow(_paneCustomPresenter, 2);
		Grid.SetRow(_menuScroll, 3);
		Grid.SetRow(_leftFooterHost, 4);
		Grid.SetRow(_paneFooterPresenter, 5);
		foreach (UIElement e in new UIElement[] { _leftButtonHost, _titleStack, _paneCustomPresenter, _menuScroll,
			_leftFooterHost, _paneFooterPresenter })
			_leftPane.Children.Add(e);

		_topPane.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_topPane.ColumnDefinitions.Add(new ColumnDefinition());
		_topPane.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(_topMenuHost, 1);
		Grid.SetColumn(_topFooterHost, 2);
		_topPane.Children.Add(_topButtonHost);
		_topPane.Children.Add(_topMenuHost);
		_topPane.Children.Add(_topFooterHost);

		_contentArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_contentArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_contentArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_contentArea.RowDefinitions.Add(new RowDefinition());
		Grid.SetRow(_headerHost, 1);
		Grid.SetRow(_overlayHost, 2);
		Grid.SetRow(_contentPresenter, 3);
		_contentArea.Children.Add(_minimalBarHost);
		_contentArea.Children.Add(_headerHost);
		_contentArea.Children.Add(_overlayHost);
		_contentArea.Children.Add(_contentPresenter);

		_contentHost.Child = _contentArea;
		_rootGrid.Children.Add(_contentHost);
		_rootGrid.Children.Add(_paneBorder);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _rootGrid);
		// The composite fills the control: the peer presenter aligns its child by the WPF content alignment (Top).
		((global::System.Windows.Controls.ContentControl)Peer).VerticalContentAlignment = global::System.Windows.VerticalAlignment.Stretch;
		((global::System.Windows.Controls.ContentControl)Peer).HorizontalContentAlignment = global::System.Windows.HorizontalAlignment.Stretch;
		_templateBuilt = true;
		UpdateTemplate();
	}

	PaneVisual ComputeVisual()
	{
		if (!IsPaneVisible)
			return PaneVisual.Hidden;
		if (PaneDisplayMode == NavigationViewPaneDisplayMode.Top)
			return PaneVisual.Top;
		switch (DisplayMode)
		{
			case NavigationViewDisplayMode.Expanded:
				return IsPaneOpen ? PaneVisual.Full : PaneVisual.Strip;
			case NavigationViewDisplayMode.Compact:
				return IsPaneOpen ? PaneVisual.Overlay : PaneVisual.Strip;
			default:
				return IsPaneOpen ? PaneVisual.Overlay : PaneVisual.Hidden;
		}
	}

	static void Place(Border host, UIElement? child)
	{
		if (ReferenceEquals(host.Child, child))
			return;
		if (child is FrameworkElement fe && fe.Parent is Border old && !ReferenceEquals(old, host))
			old.Child = null!;
		host.Child = child!;
	}

	void UpdateTemplate()
	{
		if (!_templateBuilt)
			return;
		_visual = ComputeVisual();
		bool top = _visual == PaneVisual.Top;
		bool strip = _visual == PaneVisual.Strip;
		bool overlay = _visual == PaneVisual.Overlay;
		bool paneShown = _visual != PaneVisual.Hidden;
		bool overlaySpansContent = overlay && DisplayMode == NavigationViewDisplayMode.Minimal;

		// The pane host, its width and where the content goes.
		_paneBorder.Visibility = paneShown ? Visibility.Visible : Visibility.Collapsed;
		_paneBorder.Child = top ? _topPane : _leftPane;
		_paneBorder.Background = overlay || top ? FluentBrush.Get(this, "NavigationViewExpandedPaneBackground")
			: FluentBrush.Transparent;
		Grid.SetColumn(_paneBorder, 0);
		Grid.SetRow(_paneBorder, 0);
		if (top)
		{
			Grid.SetColumnSpan(_paneBorder, 2);
			Grid.SetRowSpan(_paneBorder, 1);
			_paneBorder.Width = double.NaN;
			_paneBorder.HorizontalAlignment = HorizontalAlignment.Stretch;
			_paneColumn.Width = new GridLength(0);
			_topRow.Height = GridLength.Auto;
			Grid.SetColumn(_contentHost, 0);
			Grid.SetColumnSpan(_contentHost, 2);
			Grid.SetRow(_contentHost, 1);
			Grid.SetRowSpan(_contentHost, 1);
		}
		else
		{
			_topRow.Height = new GridLength(0);
			Grid.SetRowSpan(_paneBorder, 2);
			Grid.SetRow(_contentHost, 0);
			Grid.SetRowSpan(_contentHost, 2);
			if (overlay)
			{
				Grid.SetColumnSpan(_paneBorder, 2);
				_paneBorder.Width = OpenPaneLength;
				_paneBorder.HorizontalAlignment = HorizontalAlignment.Left;
				_paneColumn.Width = new GridLength(overlaySpansContent ? 0 : CompactPaneLength);
			}
			else
			{
				Grid.SetColumnSpan(_paneBorder, 1);
				_paneBorder.Width = double.NaN;
				_paneBorder.HorizontalAlignment = HorizontalAlignment.Stretch;
				_paneColumn.Width = new GridLength(_visual == PaneVisual.Full ? OpenPaneLength
					: strip ? CompactPaneLength : 0);
			}
			bool contentBesidePane = _paneColumn.Width.Value > 0;
			Grid.SetColumn(_contentHost, contentBesidePane ? 1 : 0);
			Grid.SetColumnSpan(_contentHost, contentBesidePane ? 1 : 2);
		}

		// The items: orientation, compactness, host.
		bool compact = strip;
		_menuPanel.Orientation = top ? Orientation.Horizontal : Orientation.Vertical;
		_footerPanel.Orientation = top ? Orientation.Horizontal : Orientation.Vertical;
		Place(_leftMenuHost, top ? null : _menuPanel);
		Place(_topMenuHost, top ? _menuPanel : null);
		Place(_leftFooterHost, top ? null : _footerPanel);
		Place(_topFooterHost, top ? _footerPanel : null);
		foreach (var c in _menu) c.Attach(this, 0, compact);
		foreach (var c in _footer) c.Attach(this, 0, compact);
		_settingsItem.Attach(this, 0, compact);
		if (!FooterMatches())
			FillFooter(false);

		// Back and toggle buttons.
		bool minimalBar = DisplayMode == NavigationViewDisplayMode.Minimal && !top && !overlay;
		_buttonBar.Orientation = top || minimalBar ? Orientation.Horizontal : Orientation.Vertical;
		Place(_leftButtonHost, !top && !minimalBar ? _buttonBar : null);
		Place(_topButtonHost, top ? _buttonBar : null);
		Place(_minimalBarHost, minimalBar ? _buttonBar : null);
		_backButton.Visibility = IsBackButtonVisible == NavigationViewBackButtonVisible.Collapsed || !IsPaneVisible
			&& !minimalBar ? Visibility.Collapsed : Visibility.Visible;
		_backButton.IsEnabled = IsBackEnabled;
		_toggleButton.Visibility = IsPaneToggleButtonVisible && !top && IsPaneVisible ? Visibility.Visible
			: Visibility.Collapsed;
		_minimalBarHost.Visibility = minimalBar ? Visibility.Visible : Visibility.Collapsed;
		// With no back or toggle button the real pane still starts its items 4 px below the top edge.
		_menuScroll.Margin = _backButton.Visibility == Visibility.Visible || _toggleButton.Visibility == Visibility.Visible
			? default : new Thickness(0, 4, 0, 0);

		// Pane text and custom content, hidden in the compact strip.
		_paneTitleText.Text = PaneTitle;
		_paneTitleText.Visibility = PaneTitle.Length > 0 && !strip ? Visibility.Visible : Visibility.Collapsed;
		_paneHeaderPresenter.Content = (strip ? null : PaneHeader)!;
		_paneCustomPresenter.Content = (strip ? null : PaneCustomOrSuggest())!;
		_paneFooterPresenter.Content = (strip ? null : PaneFooter)!;

		// An empty presenter still measures one text line: collapse it so the items start at the top of the pane.
		_paneHeaderPresenter.Visibility = _paneHeaderPresenter.Content != null ? Visibility.Visible : Visibility.Collapsed;
		_paneCustomPresenter.Visibility = _paneCustomPresenter.Content != null ? Visibility.Visible : Visibility.Collapsed;
		_paneFooterPresenter.Visibility = _paneFooterPresenter.Content != null ? Visibility.Visible : Visibility.Collapsed;

		// Beside a left pane the content is a card: a layer fill under a stroke with a rounded top-left corner.
		bool card = !top && paneShown && _paneColumn.Width.Value > 0;
		_contentHost.Background = card ? FluentBrush.Get(this, "LayerFillColorDefaultBrush") : FluentBrush.Transparent;
		_contentHost.BorderBrush = FluentBrush.Get(this, "CardStrokeColorDefaultBrush");
		_contentHost.BorderThickness = card ? new Thickness(1, 1, 0, 0) : default;
		_contentHost.CornerRadius = card ? new CornerRadius(8, 0, 0, 0) : default;

		UpdateHeader();
		Place(_overlayHost, ContentOverlay);
		UpdateTemplateSettings();
	}

	void UpdateHeader()
	{
		object? header = Header;
		bool show = header != null && (AlwaysShowHeader || DisplayMode == NavigationViewDisplayMode.Minimal);
		_headerHost.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
		if (!show)
		{
			_headerHost.Child = null!;
			return;
		}
		if (header is UIElement element)
			Place(_headerHost, element);
		else if (!ShowHeaderWithTemplate(header!))
		{
			_headerText.Text = header!.ToString() ?? string.Empty;
			if (!ReferenceEquals(_headerHost.Child, _headerText))
				_headerHost.Child = _headerText;
		}
	}

	void FillItems(StackPanel panel, List<NavigationViewItemBase> containers)
	{
		panel.Children.Clear();
		foreach (var c in containers)
			panel.Children.Add(c);
		foreach (var c in containers)
			c.Attach(this, 0, _visual == PaneVisual.Strip);
		OnTreeChanged();
	}

	bool FooterMatches()
	{
		var children = _footerPanel.Children;
		int n = 0;
		foreach (var c in _footer)
			if (n >= children.Count || !ReferenceEquals(children[n++], c))
				return false;
		if (IsSettingsVisible && (n >= children.Count || !ReferenceEquals(children[n++], _settingsItem)))
			return false;
		return n == children.Count;
	}

	void FillFooter() => FillFooter(true);

	void FillFooter(bool notify)
	{
		_footerPanel.Children.Clear();
		foreach (var c in _footer)
			_footerPanel.Children.Add(c);
		if (IsSettingsVisible)
			_footerPanel.Children.Add(_settingsItem);
		foreach (var c in _footer)
			c.Attach(this, 0, _visual == PaneVisual.Strip);
		if (notify)
			OnTreeChanged();
	}
}
