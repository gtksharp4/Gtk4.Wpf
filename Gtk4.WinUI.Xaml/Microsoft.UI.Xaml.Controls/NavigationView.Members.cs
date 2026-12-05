using System.Linq;
using System.Runtime.CompilerServices;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// HeaderTemplate, the container and toggle button styles, SelectionFollowsFocus, TemplateSettings and the stored
/// options of the NavigationView. IsTitleBarAutoPaddingEnabled, OverflowLabelMode and ShoulderNavigationEnabled are
/// stored only: the layer has no title bar inset, no overflow menu and no gamepad shoulder navigation.
/// </summary>
public partial class NavigationView
{
	readonly NavigationViewTemplateSettings _templateSettings = new NavigationViewTemplateSettings();
	readonly ContentPresenter _headerPresenter = new ContentPresenter();
	readonly ConditionalWeakTable<NavigationViewItemBase, Style> _appliedStyles =
		new ConditionalWeakTable<NavigationViewItemBase, Style>();

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty IsTitleBarAutoPaddingEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsTitleBarAutoPaddingEnabled), typeof(bool), typeof(NavigationView), new PropertyMetadata(true));

	public static DependencyProperty MenuItemContainerStyleProperty { get; } = DependencyProperty.Register(
		nameof(MenuItemContainerStyle), typeof(Style), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty MenuItemContainerStyleSelectorProperty { get; } = DependencyProperty.Register(
		nameof(MenuItemContainerStyleSelector), typeof(StyleSelector), typeof(NavigationView),
		new PropertyMetadata(null!));

	public static DependencyProperty OverflowLabelModeProperty { get; } = DependencyProperty.Register(
		nameof(OverflowLabelMode), typeof(NavigationViewOverflowLabelMode), typeof(NavigationView),
		new PropertyMetadata(NavigationViewOverflowLabelMode.MoreLabel));

	public static DependencyProperty PaneToggleButtonStyleProperty { get; } = DependencyProperty.Register(
		nameof(PaneToggleButtonStyle), typeof(Style), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty SelectionFollowsFocusProperty { get; } = DependencyProperty.Register(
		nameof(SelectionFollowsFocus), typeof(NavigationViewSelectionFollowsFocus), typeof(NavigationView),
		new PropertyMetadata(NavigationViewSelectionFollowsFocus.Disabled));

	public static DependencyProperty ShoulderNavigationEnabledProperty { get; } = DependencyProperty.Register(
		nameof(ShoulderNavigationEnabled), typeof(NavigationViewShoulderNavigationEnabled), typeof(NavigationView),
		new PropertyMetadata(NavigationViewShoulderNavigationEnabled.Never));

	public static DependencyProperty TemplateSettingsProperty { get; } = DependencyProperty.Register(
		nameof(TemplateSettings), typeof(NavigationViewTemplateSettings), typeof(NavigationView),
		new PropertyMetadata(null!));

	/// <summary>The template of a Header that is not an element.</summary>
	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	public bool IsTitleBarAutoPaddingEnabled
	{
		get => (bool)GetValue(IsTitleBarAutoPaddingEnabledProperty);
		set => SetValue(IsTitleBarAutoPaddingEnabledProperty, value);
	}

	/// <summary>The style of each menu and footer item container that has no style of its own.</summary>
	public Style MenuItemContainerStyle
	{
		get => (Style)GetValue(MenuItemContainerStyleProperty);
		set => SetValue(MenuItemContainerStyleProperty, value);
	}

	/// <summary>Chooses the container style per item while MenuItemContainerStyle is not set.</summary>
	public StyleSelector MenuItemContainerStyleSelector
	{
		get => (StyleSelector)GetValue(MenuItemContainerStyleSelectorProperty);
		set => SetValue(MenuItemContainerStyleSelectorProperty, value);
	}

	public NavigationViewOverflowLabelMode OverflowLabelMode
	{
		get => (NavigationViewOverflowLabelMode)GetValue(OverflowLabelModeProperty);
		set => SetValue(OverflowLabelModeProperty, value);
	}

	/// <summary>The style of the pane toggle (hamburger) button.</summary>
	public Style PaneToggleButtonStyle
	{
		get => (Style)GetValue(PaneToggleButtonStyleProperty);
		set => SetValue(PaneToggleButtonStyleProperty, value);
	}

	/// <summary>With Enabled, an item that takes the keyboard focus is selected.</summary>
	public NavigationViewSelectionFollowsFocus SelectionFollowsFocus
	{
		get => (NavigationViewSelectionFollowsFocus)GetValue(SelectionFollowsFocusProperty);
		set => SetValue(SelectionFollowsFocusProperty, value);
	}

	public NavigationViewShoulderNavigationEnabled ShoulderNavigationEnabled
	{
		get => (NavigationViewShoulderNavigationEnabled)GetValue(ShoulderNavigationEnabledProperty);
		set => SetValue(ShoulderNavigationEnabledProperty, value);
	}

	public NavigationViewTemplateSettings TemplateSettings => _templateSettings;

	void ApplyMemberToPeer(DependencyProperty dp, object? value)
	{
		if (dp == PaneToggleButtonStyleProperty)
			_toggleButton.Style = (Style)value!;
		else if (dp == MenuItemContainerStyleProperty || dp == MenuItemContainerStyleSelectorProperty)
			ApplyContainerStyles();
		else if (dp == HeaderTemplateProperty)
		{
			_headerPresenter.ContentTemplate = (DataTemplate)value!;
			UpdateTemplate();
		}
		else if (dp == SelectionFollowsFocusProperty)
			UpdateTemplateSettings();
	}

	/// <summary>Whether the header is shown through HeaderTemplate (a non-element Header with a template).</summary>
	bool ShowHeaderWithTemplate(object header)
	{
		if (HeaderTemplate == null || header is UIElement)
			return false;
		_headerPresenter.ContentTemplate = HeaderTemplate;
		_headerPresenter.Content = header;
		if (!ReferenceEquals(_headerHost.Child, _headerPresenter))
			_headerHost.Child = _headerPresenter;
		return true;
	}

	/// <summary>Gives the menu and footer containers the style (or the selected style) that they have none of.</summary>
	void ApplyContainerStyles()
	{
		var style = MenuItemContainerStyle;
		var selector = MenuItemContainerStyleSelector;
		foreach (var c in AllContainers().Where(x => !ReferenceEquals(x, _settingsItem)))
		{
			var wanted = style ?? selector?.SelectStyle(c.DataItem, c);
			bool ours = _appliedStyles.TryGetValue(c, out var applied) && ReferenceEquals(applied, c.Style);
			if (c.Style != null && !ours)
				continue;
			if (!ReferenceEquals(c.Style, wanted))
				c.Style = wanted!;
			_appliedStyles.Remove(c);
			if (wanted != null)
				_appliedStyles.Add(c, wanted);
		}
	}

	/// <summary>An item took the focus: with SelectionFollowsFocus Enabled it becomes the selected item.</summary>
	internal void OnItemFocused(NavigationViewItemBase container)
	{
		if (SelectionFollowsFocus != NavigationViewSelectionFollowsFocus.Enabled
			|| container is not NavigationViewItem { SelectsOnInvoked: true }
			|| ReferenceEquals(SelectedItem, container.DataItem))
			return;
		SelectedItem = container.DataItem;
	}

	void UpdateTemplateSettings()
	{
		var s = _templateSettings;
		bool top = _visual == PaneVisual.Top;
		s.Set(NavigationViewTemplateSettings.LeftPaneVisibilityProperty,
			!top && _visual != PaneVisual.Hidden ? Visibility.Visible : Visibility.Collapsed);
		s.Set(NavigationViewTemplateSettings.TopPaneVisibilityProperty, top ? Visibility.Visible : Visibility.Collapsed);
		s.Set(NavigationViewTemplateSettings.BackButtonVisibilityProperty, _backButton.Visibility);
		s.Set(NavigationViewTemplateSettings.PaneToggleButtonVisibilityProperty, _toggleButton.Visibility);
		s.Set(NavigationViewTemplateSettings.OverflowButtonVisibilityProperty, Visibility.Collapsed);
		s.Set(NavigationViewTemplateSettings.OpenPaneLengthProperty, OpenPaneLength);
		s.Set(NavigationViewTemplateSettings.PaneToggleButtonWidthProperty, _toggleButton.MinWidth);
		s.Set(NavigationViewTemplateSettings.SingleSelectionFollowsFocusProperty,
			SelectionFollowsFocus == NavigationViewSelectionFollowsFocus.Enabled);
	}
}
