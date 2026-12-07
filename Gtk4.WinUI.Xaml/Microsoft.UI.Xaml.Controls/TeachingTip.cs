using System;
using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A callout with a title, subtitle, content and up to two buttons, shown in the window's overlay near its Target
/// (or at the bottom centre of the window without one) while IsOpen. A close button, light dismiss or code closes it
/// through Closing (cancellable) and Closed, both with the reason. The tail (TailVisibility), PreferredPlacement Center,
/// ShouldConstrainToRootBounds, the template settings and the button styles are stored or approximated only: there is
/// no tail, and Center places the tip like Auto.
/// </summary>
public partial class TeachingTip : ContentControl
{
	readonly Popup _popup = new Popup();
	readonly Border _card = new Border
	{
		BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), MinWidth = 320, MaxWidth = 336,
	};
	readonly StackPanel _stack = new StackPanel();
	readonly Border _heroTop = new Border { Visibility = Visibility.Collapsed };
	readonly Border _heroBottom = new Border { Visibility = Visibility.Collapsed };
	readonly Grid _titleRow = new Grid { Margin = new Thickness(16, 16, 16, 0), Visibility = Visibility.Collapsed };
	readonly Border _iconHost = new Border { Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Top };
	readonly StackPanel _titles = new StackPanel();
	readonly TextBlock _title = new TextBlock
	{
		FontSize = 14, FontWeight = new global::Windows.UI.Text.FontWeight(600), TextWrapping = TextWrapping.Wrap,
		Visibility = Visibility.Collapsed,
	};
	readonly TextBlock _subtitle = new TextBlock
	{
		FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0),
		Visibility = Visibility.Collapsed,
	};
	readonly ContentPresenter _content = new ContentPresenter { Margin = new Thickness(16, 8, 16, 0) };
	readonly Grid _buttons = new Grid { Margin = new Thickness(16, 16, 16, 16), Visibility = Visibility.Collapsed };
	readonly Button _action = new Button { Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Stretch };
	readonly Button _close = new Button { Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Stretch };
	readonly Button _alternateClose = new Button
	{
		Content = "\u2715", Width = 24, Height = 24, Padding = new Thickness(0), FontSize = 10,
		VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(8, 0, 0, 0), Visibility = Visibility.Collapsed,
	};
	TypedEventHandler<TeachingTip, object>? _actionButtonClick;
	TypedEventHandler<TeachingTip, object>? _closeButtonClick;
	TypedEventHandler<TeachingTip, TeachingTipClosedEventArgs>? _closed;
	TypedEventHandler<TeachingTip, TeachingTipClosingEventArgs>? _closing;
	TeachingTipCloseReason _reason = TeachingTipCloseReason.Programmatic;
	bool _shown;
	bool _closingByUs;
	bool _closeApproved;
	bool _reverting;

	public TeachingTip()
	{
		_titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_titleRow.ColumnDefinitions.Add(new ColumnDefinition());
		_titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(_alternateClose, 2);
		_titleRow.Children.Add(_alternateClose);
		Grid.SetColumn(_titles, 1);
		_titles.Children.Add(_title);
		_titles.Children.Add(_subtitle);
		_titleRow.Children.Add(_iconHost);
		_titleRow.Children.Add(_titles);
		_buttons.ColumnDefinitions.Add(new ColumnDefinition());
		_buttons.ColumnDefinitions.Add(new ColumnDefinition());
		Grid.SetColumn(_close, 1);
		_action.Margin = new Thickness(0, 0, 4, 0);
		_close.Margin = new Thickness(4, 0, 0, 0);
		_buttons.Children.Add(_action);
		_buttons.Children.Add(_close);
		_stack.Children.Add(_heroTop);
		_stack.Children.Add(_titleRow);
		_stack.Children.Add(_content);
		_stack.Children.Add(_buttons);
		_stack.Children.Add(_heroBottom);
		_card.Child = _stack;
		_popup.Child = _card;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _popup);
		_action.Click += (s, e) =>
		{
			_actionButtonClick?.Invoke(this, null!);
			Run(ActionButtonCommand, ActionButtonCommandParameter);
		};
		_alternateClose.Click += (s, e) => OnCloseButtonClick();
		_close.Click += (s, e) => OnCloseButtonClick();
		_popup.Closed += OnPopupClosed;
		_card.SizeChanged += (s, e) =>
		{
			if (Target == null)
				Reposition();
		};
		Loaded += (s, e) => SyncPopup();
		UpdateLook();
	}

	public static DependencyProperty ActionButtonCommandProperty { get; } = DependencyProperty.Register(
		nameof(ActionButtonCommand), typeof(ICommand), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty ActionButtonCommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(ActionButtonCommandParameter), typeof(object), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty ActionButtonContentProperty { get; } = DependencyProperty.Register(
		nameof(ActionButtonContent), typeof(object), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty ActionButtonStyleProperty { get; } = DependencyProperty.Register(
		nameof(ActionButtonStyle), typeof(Style), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty CloseButtonCommandProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonCommand), typeof(ICommand), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty CloseButtonCommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonCommandParameter), typeof(object), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty CloseButtonContentProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonContent), typeof(object), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty CloseButtonStyleProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonStyle), typeof(Style), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty HeroContentProperty { get; } = DependencyProperty.Register(
		nameof(HeroContent), typeof(UIElement), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty HeroContentPlacementProperty { get; } = DependencyProperty.Register(
		nameof(HeroContentPlacement), typeof(TeachingTipHeroContentPlacementMode), typeof(TeachingTip),
		new PropertyMetadata(TeachingTipHeroContentPlacementMode.Auto));

	public static DependencyProperty IconSourceProperty { get; } = DependencyProperty.Register(
		nameof(IconSource), typeof(IconSource), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty IsLightDismissEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsLightDismissEnabled), typeof(bool), typeof(TeachingTip), new PropertyMetadata(false));

	public static DependencyProperty IsOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsOpen), typeof(bool), typeof(TeachingTip), new PropertyMetadata(false));

	public static DependencyProperty PlacementMarginProperty { get; } = DependencyProperty.Register(
		nameof(PlacementMargin), typeof(Thickness), typeof(TeachingTip), new PropertyMetadata(default(Thickness)));

	public static DependencyProperty PreferredPlacementProperty { get; } = DependencyProperty.Register(
		nameof(PreferredPlacement), typeof(TeachingTipPlacementMode), typeof(TeachingTip),
		new PropertyMetadata(TeachingTipPlacementMode.Auto));

	public static DependencyProperty ShouldConstrainToRootBoundsProperty { get; } = DependencyProperty.Register(
		nameof(ShouldConstrainToRootBounds), typeof(bool), typeof(TeachingTip), new PropertyMetadata(true));

	public static DependencyProperty SubtitleProperty { get; } = DependencyProperty.Register(
		nameof(Subtitle), typeof(string), typeof(TeachingTip), new PropertyMetadata(string.Empty));

	public static DependencyProperty TailVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(TailVisibility), typeof(TeachingTipTailVisibility), typeof(TeachingTip),
		new PropertyMetadata(TeachingTipTailVisibility.Auto));

	public static DependencyProperty TargetProperty { get; } = DependencyProperty.Register(
		nameof(Target), typeof(FrameworkElement), typeof(TeachingTip), new PropertyMetadata(null!));

	public static DependencyProperty TitleProperty { get; } = DependencyProperty.Register(
		nameof(Title), typeof(string), typeof(TeachingTip), new PropertyMetadata(string.Empty));

	public ICommand ActionButtonCommand
	{
		get => (ICommand)GetValue(ActionButtonCommandProperty);
		set => SetValue(ActionButtonCommandProperty, value);
	}

	public object ActionButtonCommandParameter
	{
		get => GetValue(ActionButtonCommandParameterProperty);
		set => SetValue(ActionButtonCommandParameterProperty, value);
	}

	public object ActionButtonContent
	{
		get => GetValue(ActionButtonContentProperty);
		set => SetValue(ActionButtonContentProperty, value);
	}

	/// <summary>Stored only.</summary>
	public Style ActionButtonStyle
	{
		get => (Style)GetValue(ActionButtonStyleProperty);
		set => SetValue(ActionButtonStyleProperty, value);
	}

	public ICommand CloseButtonCommand
	{
		get => (ICommand)GetValue(CloseButtonCommandProperty);
		set => SetValue(CloseButtonCommandProperty, value);
	}

	public object CloseButtonCommandParameter
	{
		get => GetValue(CloseButtonCommandParameterProperty);
		set => SetValue(CloseButtonCommandParameterProperty, value);
	}

	public object CloseButtonContent
	{
		get => GetValue(CloseButtonContentProperty);
		set => SetValue(CloseButtonContentProperty, value);
	}

	/// <summary>Stored only.</summary>
	public Style CloseButtonStyle
	{
		get => (Style)GetValue(CloseButtonStyleProperty);
		set => SetValue(CloseButtonStyleProperty, value);
	}

	public UIElement HeroContent
	{
		get => (UIElement)GetValue(HeroContentProperty);
		set => SetValue(HeroContentProperty, value);
	}

	public TeachingTipHeroContentPlacementMode HeroContentPlacement
	{
		get => (TeachingTipHeroContentPlacementMode)GetValue(HeroContentPlacementProperty);
		set => SetValue(HeroContentPlacementProperty, value);
	}

	public IconSource IconSource
	{
		get => (IconSource)GetValue(IconSourceProperty);
		set => SetValue(IconSourceProperty, value);
	}

	/// <summary>When set, a press outside the tip closes it with the LightDismiss reason.</summary>
	public bool IsLightDismissEnabled
	{
		get => (bool)GetValue(IsLightDismissEnabledProperty);
		set => SetValue(IsLightDismissEnabledProperty, value);
	}

	public bool IsOpen
	{
		get => (bool)GetValue(IsOpenProperty);
		set => SetValue(IsOpenProperty, value);
	}

	/// <summary>The gap between the tip and its Target.</summary>
	public Thickness PlacementMargin
	{
		get => (Thickness)GetValue(PlacementMarginProperty);
		set => SetValue(PlacementMarginProperty, value);
	}

	public TeachingTipPlacementMode PreferredPlacement
	{
		get => (TeachingTipPlacementMode)GetValue(PreferredPlacementProperty);
		set => SetValue(PreferredPlacementProperty, value);
	}

	/// <summary>Stored only: the tip always stays inside the window.</summary>
	public bool ShouldConstrainToRootBounds
	{
		get => (bool)GetValue(ShouldConstrainToRootBoundsProperty);
		set => SetValue(ShouldConstrainToRootBoundsProperty, value);
	}

	public string Subtitle
	{
		get => (string)GetValue(SubtitleProperty);
		set => SetValue(SubtitleProperty, value);
	}

	/// <summary>Stored only: no tail is drawn.</summary>
	public TeachingTipTailVisibility TailVisibility
	{
		get => (TeachingTipTailVisibility)GetValue(TailVisibilityProperty);
		set => SetValue(TailVisibilityProperty, value);
	}

	public FrameworkElement Target
	{
		get => (FrameworkElement)GetValue(TargetProperty);
		set => SetValue(TargetProperty, value);
	}

	public string Title
	{
		get => (string)GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	public event TypedEventHandler<TeachingTip, object> ActionButtonClick
	{
		add => _actionButtonClick += value;
		remove => _actionButtonClick -= value;
	}

	public event TypedEventHandler<TeachingTip, object> CloseButtonClick
	{
		add => _closeButtonClick += value;
		remove => _closeButtonClick -= value;
	}

	public event TypedEventHandler<TeachingTip, TeachingTipClosedEventArgs> Closed
	{
		add => _closed += value;
		remove => _closed -= value;
	}

	public event TypedEventHandler<TeachingTip, TeachingTipClosingEventArgs> Closing
	{
		add => _closing += value;
		remove => _closing -= value;
	}

	/// <summary>The popup that carries the tip (tests).</summary>
	internal Popup TipPopup => _popup;

	internal UIElement Card => _card;

	internal Button ActionButton => _action;

	internal Button CloseButton => _close;

	internal Button AlternateCloseButton => _alternateClose;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _popup };

	internal override void PresentContent(object? content)
	{
		_content.ContentTemplate = ContentTemplate;
		_content.ContentTemplateSelector = ContentTemplateSelector;
		_content.Content = content!;
		_content.Visibility = content != null ? Visibility.Visible : Visibility.Collapsed;
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme) => UpdateLook();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyMemberToPeer(dp, value);
		if (dp == IsOpenProperty)
			OnIsOpenChanged((bool)value!);
		else if (dp == TitleProperty || dp == SubtitleProperty || dp == IconSourceProperty)
			UpdateHeader();
		else if (dp == ActionButtonContentProperty || dp == CloseButtonContentProperty)
			UpdateButtons();
		else if (dp == HeroContentProperty || dp == HeroContentPlacementProperty)
			UpdateHero();
		else if (dp == IsLightDismissEnabledProperty)
		{
			_popup.IsLightDismissEnabled = (bool)value!;
			UpdateHeader();
		}
		else if (dp == TargetProperty || dp == PreferredPlacementProperty || dp == PlacementMarginProperty)
			Reposition();
	}

	// Opening and closing ----------------------------------------------------------------------------------------

	void OnIsOpenChanged(bool open)
	{
		if (_reverting)
			return;
		if (open)
		{
			SyncPopup();
			return;
		}
		if (!_shown)
			return;
		var reason = _reason;
		if (Cancelled(reason))
		{
			_reverting = true;
			try { IsOpen = true; }
			finally { _reverting = false; }
			return;
		}
		HidePopup();
		_closed?.Invoke(this, new TeachingTipClosedEventArgs(reason));
	}

	bool Cancelled(TeachingTipCloseReason reason)
	{
		if (_closeApproved)
			return false;
		var args = new TeachingTipClosingEventArgs(reason);
		_closing?.Invoke(this, args);
		args.Raised(() =>
		{
			if (args.Cancel)
				return;
			// The deferrals are complete and Closing did not cancel: close now, without asking again.
			_closeApproved = true;
			try { RequestClose(reason); }
			finally { _closeApproved = false; }
		});
		return args.Cancel || args.IsDeferred;
	}

	/// <summary>A close button or code asks to close: IsOpen goes false unless Closing cancels.</summary>
	void RequestClose(TeachingTipCloseReason reason)
	{
		_reason = reason;
		try { IsOpen = false; }
		finally { _reason = TeachingTipCloseReason.Programmatic; }
	}

	void SyncPopup()
	{
		if (!IsOpen || _shown || XamlRoot == null)
			return;
		_shown = true;
		_popup.IsLightDismissEnabled = IsLightDismissEnabled;
		_popup.PlacementTarget = Target;
		_popup.DesiredPlacement = ToPopupPlacement(PreferredPlacement);
		_popup.IsOpen = true;
		Reposition();
	}

	void HidePopup()
	{
		_shown = false;
		_closingByUs = true;
		try { _popup.IsOpen = false; }
		finally { _closingByUs = false; }
	}

	// The popup closed by itself: the press on the light dismiss layer.
	void OnPopupClosed(object? sender, object e)
	{
		if (_closingByUs || !_shown)
			return;
		if (Cancelled(TeachingTipCloseReason.LightDismiss))
		{
			_popup.IsOpen = true;
			return;
		}
		_shown = false;
		_reverting = true;
		try { IsOpen = false; }
		finally { _reverting = false; }
		_closed?.Invoke(this, new TeachingTipClosedEventArgs(TeachingTipCloseReason.LightDismiss));
	}

	static PopupPlacementMode ToPopupPlacement(TeachingTipPlacementMode mode) => mode switch
	{
		TeachingTipPlacementMode.Top => PopupPlacementMode.Top,
		TeachingTipPlacementMode.Bottom => PopupPlacementMode.Bottom,
		TeachingTipPlacementMode.Left => PopupPlacementMode.Left,
		TeachingTipPlacementMode.Right => PopupPlacementMode.Right,
		TeachingTipPlacementMode.TopRight => PopupPlacementMode.TopEdgeAlignedRight,
		TeachingTipPlacementMode.TopLeft => PopupPlacementMode.TopEdgeAlignedLeft,
		TeachingTipPlacementMode.BottomRight => PopupPlacementMode.BottomEdgeAlignedRight,
		TeachingTipPlacementMode.BottomLeft => PopupPlacementMode.BottomEdgeAlignedLeft,
		TeachingTipPlacementMode.LeftTop => PopupPlacementMode.LeftEdgeAlignedTop,
		TeachingTipPlacementMode.LeftBottom => PopupPlacementMode.LeftEdgeAlignedBottom,
		TeachingTipPlacementMode.RightTop => PopupPlacementMode.RightEdgeAlignedTop,
		TeachingTipPlacementMode.RightBottom => PopupPlacementMode.RightEdgeAlignedBottom,
		_ => PopupPlacementMode.Auto,
	};

	void Reposition()
	{
		if (!_shown)
			return;
		_popup.PlacementTarget = Target;
		_popup.DesiredPlacement = ToPopupPlacement(PreferredPlacement);
		var margin = PlacementMargin;
		if (Target != null)
		{
			// The margin keeps the tip off the target on the side it sits.
			_popup.HorizontalOffset = margin.Left - margin.Right;
			_popup.VerticalOffset = margin.Top - margin.Bottom;
			return;
		}
		var window = XamlRoot?.Window;
		if (window == null)
			return;
		var bounds = window.OverlaySize;
		_card.Measure(new global::Windows.Foundation.Size(bounds.Width, bounds.Height));
		var origin = window.RectInOverlay(_popup.Peer, null).TopLeft;
		double width = _card.ActualWidth > 0 ? _card.ActualWidth : _card.Peer.DesiredSize.Width;
		double height = _card.ActualHeight > 0 ? _card.ActualHeight : _card.Peer.DesiredSize.Height;
		_popup.HorizontalOffset = (bounds.Width - width) / 2 - origin.X;
		_popup.VerticalOffset = bounds.Height - height - 24 - origin.Y;
	}

	// Content --------------------------------------------------------------------------------------------------

	static void Run(ICommand? command, object? parameter)
	{
		if (command != null && command.CanExecute(parameter))
			command.Execute(parameter);
	}

	void OnCloseButtonClick()
	{
		_closeButtonClick?.Invoke(this, null!);
		Run(CloseButtonCommand, CloseButtonCommandParameter);
		RequestClose(TeachingTipCloseReason.CloseButton);
	}

	void UpdateHeader()
	{
		_title.Text = Title;
		_title.Visibility = Title.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
		_subtitle.Text = Subtitle;
		_subtitle.Visibility = Subtitle.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
		var icon = IconSourceElements.Create(IconSource);
		_iconHost.Child = icon!;
		_iconHost.Visibility = icon != null ? Visibility.Visible : Visibility.Collapsed;
		bool alternate = CloseButtonContent == null && !IsLightDismissEnabled;
		_alternateClose.Visibility = alternate ? Visibility.Visible : Visibility.Collapsed;
		_titleRow.Visibility = alternate || Title.Length > 0 || Subtitle.Length > 0 || icon != null
			? Visibility.Visible : Visibility.Collapsed;
	}

	void UpdateButtons()
	{
		_action.Content = ActionButtonContent;
		_action.Visibility = ActionButtonContent != null ? Visibility.Visible : Visibility.Collapsed;
		_close.Content = CloseButtonContent;
		_close.Visibility = CloseButtonContent != null ? Visibility.Visible : Visibility.Collapsed;
		_buttons.Visibility = ActionButtonContent != null || CloseButtonContent != null
			? Visibility.Visible : Visibility.Collapsed;
		// One button takes the whole row.
		Grid.SetColumnSpan(_action, CloseButtonContent == null ? 2 : 1);
		Grid.SetColumnSpan(_close, ActionButtonContent == null ? 2 : 1);
		Grid.SetColumn(_close, ActionButtonContent == null ? 0 : 1);
		UpdateHeader();
	}

	void UpdateHero()
	{
		var hero = HeroContent;
		_heroTop.Child = null!;
		_heroBottom.Child = null!;
		_heroTop.Visibility = Visibility.Collapsed;
		_heroBottom.Visibility = Visibility.Collapsed;
		if (hero == null)
			return;
		var host = HeroContentPlacement == TeachingTipHeroContentPlacementMode.Bottom ? _heroBottom : _heroTop;
		host.Child = hero;
		host.Visibility = Visibility.Visible;
	}

	void UpdateLook()
	{
		_card.Background = FluentBrush.Get(this, "SolidBackgroundFillColorSecondaryBrush");
		_card.BorderBrush = FluentBrush.Get(this, "SurfaceStrokeColorFlyoutBrush");
	}
}
