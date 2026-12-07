using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public enum InfoBarSeverity
{
	Informational = 0,
	Success = 1,
	Warning = 2,
	Error = 3,
}

public enum InfoBarCloseReason
{
	CloseButton = 0,
	Programmatic = 1,
}

public class InfoBarClosedEventArgs
{
	internal InfoBarClosedEventArgs(InfoBarCloseReason reason)
	{
		Reason = reason;
	}

	public InfoBarCloseReason Reason { get; }
}

public class InfoBarClosingEventArgs
{
	internal InfoBarClosingEventArgs(InfoBarCloseReason reason)
	{
		Reason = reason;
	}

	public InfoBarCloseReason Reason { get; }

	public bool Cancel { get; set; }
}

/// <summary>
/// An inline message: severity icon and colour, title, message, optional content and action button, and a close button.
/// The icon is a text glyph; CloseButtonStyle is not supported.
/// </summary>
public partial class InfoBar : Control
{
	readonly Border _frame = new Border
	{
		CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1),
		Visibility = Visibility.Collapsed,
	};
	readonly Grid _grid = new Grid { MinHeight = 48 };
	// The severity icon: a 16 px disc in the severity colour with a drawn glyph (the icon font is not on every platform).
	readonly Grid _icon = new Grid
	{
		Width = 16, Height = 16, Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
	};
	readonly StackPanel _text = new StackPanel
	{
		Orientation = Orientation.Horizontal, Margin = new Thickness(14, 12, 12, 12),
		VerticalAlignment = VerticalAlignment.Center,
	};
	readonly TextBlock _title = new TextBlock { FontWeight = new global::Windows.UI.Text.FontWeight(600) };
	readonly TextBlock _message = new TextBlock { Margin = new Thickness(12, 0, 0, 0) };
	readonly ContentPresenter _content = new ContentPresenter();
	readonly Border _actionHost = new Border { VerticalAlignment = VerticalAlignment.Center };
	readonly Button _close = new Button
	{
		Width = 38, Height = 32, Margin = new Thickness(4, 0, 6, 0), BorderThickness = new Thickness(0),
		Background = FluentBrush.Transparent,
		Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center,
		VerticalContentAlignment = VerticalAlignment.Center,
		VerticalAlignment = VerticalAlignment.Center,
	};
	TypedEventHandler<InfoBar, object>? _closeButtonClick;
	TypedEventHandler<InfoBar, InfoBarClosingEventArgs>? _closing;
	TypedEventHandler<InfoBar, InfoBarClosedEventArgs>? _closed;
	InfoBarCloseReason _reason = InfoBarCloseReason.Programmatic;
	bool _reverting;

	public InfoBar()
	{
		_text.Children.Add(_title);
		_text.Children.Add(_message);
		_grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_grid.ColumnDefinitions.Add(new ColumnDefinition());
		_grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_grid.RowDefinitions.Add(new RowDefinition());
		_grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		Grid.SetColumn(_text, 1);
		Grid.SetColumn(_content, 1);
		Grid.SetRow(_content, 1);
		Grid.SetColumnSpan(_content, 2);
		_content.Margin = new Thickness(12, 0, 12, 12);
		_content.Visibility = Visibility.Collapsed;
		Grid.SetColumn(_actionHost, 2);
		Grid.SetColumn(_close, 3);
		_grid.Children.Add(_icon);
		_grid.Children.Add(_text);
		_grid.Children.Add(_content);
		_grid.Children.Add(_actionHost);
		_grid.Children.Add(_close);
		_frame.Child = _grid;
		Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_close, "Close");
		_close.Click += (s, e) =>
		{
			_closeButtonClick?.Invoke(this, null!);
			var command = CloseButtonCommand;
			if (command != null && command.CanExecute(CloseButtonCommandParameter))
				command.Execute(CloseButtonCommandParameter);
			_reason = InfoBarCloseReason.CloseButton;
			try { IsOpen = false; }
			finally { _reason = InfoBarCloseReason.Programmatic; }
		};
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _frame);
		HorizontalAlignment = HorizontalAlignment.Stretch;
		Update();
	}

	public static DependencyProperty IsOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsOpen), typeof(bool), typeof(InfoBar), new PropertyMetadata(false));

	public static DependencyProperty IsClosableProperty { get; } = DependencyProperty.Register(
		nameof(IsClosable), typeof(bool), typeof(InfoBar), new PropertyMetadata(true));

	public static DependencyProperty IsIconVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsIconVisible), typeof(bool), typeof(InfoBar), new PropertyMetadata(true));

	public static DependencyProperty TitleProperty { get; } = DependencyProperty.Register(
		nameof(Title), typeof(string), typeof(InfoBar), new PropertyMetadata(string.Empty));

	public static DependencyProperty MessageProperty { get; } = DependencyProperty.Register(
		nameof(Message), typeof(string), typeof(InfoBar), new PropertyMetadata(string.Empty));

	public static DependencyProperty SeverityProperty { get; } = DependencyProperty.Register(
		nameof(Severity), typeof(InfoBarSeverity), typeof(InfoBar), new PropertyMetadata(InfoBarSeverity.Informational));

	public static DependencyProperty IconSourceProperty { get; } = DependencyProperty.Register(
		nameof(IconSource), typeof(IconSource), typeof(InfoBar), new PropertyMetadata(null!));

	public static DependencyProperty ActionButtonProperty { get; } = DependencyProperty.Register(
		nameof(ActionButton), typeof(ButtonBase), typeof(InfoBar), new PropertyMetadata(null!));

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(object), typeof(InfoBar), new PropertyMetadata(null!));

	public static DependencyProperty CloseButtonCommandProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonCommand), typeof(ICommand), typeof(InfoBar), new PropertyMetadata(null!));

	public static DependencyProperty CloseButtonCommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonCommandParameter), typeof(object), typeof(InfoBar), new PropertyMetadata(null!));

	public bool IsOpen
	{
		get => (bool)GetValue(IsOpenProperty);
		set => SetValue(IsOpenProperty, value);
	}

	public bool IsClosable
	{
		get => (bool)GetValue(IsClosableProperty);
		set => SetValue(IsClosableProperty, value);
	}

	public bool IsIconVisible
	{
		get => (bool)GetValue(IsIconVisibleProperty);
		set => SetValue(IsIconVisibleProperty, value);
	}

	public string Title
	{
		get => (string)GetValue(TitleProperty);
		set => SetValue(TitleProperty, value ?? string.Empty);
	}

	public string Message
	{
		get => (string)GetValue(MessageProperty);
		set => SetValue(MessageProperty, value ?? string.Empty);
	}

	public InfoBarSeverity Severity
	{
		get => (InfoBarSeverity)GetValue(SeverityProperty);
		set => SetValue(SeverityProperty, value);
	}

	public IconSource IconSource
	{
		get => (IconSource)GetValue(IconSourceProperty);
		set => SetValue(IconSourceProperty, value);
	}

	public ButtonBase ActionButton
	{
		get => (ButtonBase)GetValue(ActionButtonProperty);
		set => SetValue(ActionButtonProperty, value);
	}

	public object Content
	{
		get => GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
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

	public event TypedEventHandler<InfoBar, object> CloseButtonClick
	{
		add => _closeButtonClick += value;
		remove => _closeButtonClick -= value;
	}

	public event TypedEventHandler<InfoBar, InfoBarClosingEventArgs> Closing
	{
		add => _closing += value;
		remove => _closing -= value;
	}

	public event TypedEventHandler<InfoBar, InfoBarClosedEventArgs> Closed
	{
		add => _closed += value;
		remove => _closed -= value;
	}

	internal Button CloseButton => _close;

	internal Border Frame => _frame;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _frame };

	internal override void OnActualThemeChangedCore(ElementTheme theme) => Update();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyMemberToPeer(dp, value);
		if (dp == IsOpenProperty) OnIsOpenChanged((bool)value!);
		else if (dp == ActionButtonProperty) _actionHost.Child = (UIElement)value!;
		else if (dp == ContentTemplateProperty)
			_content.ContentTemplate = (DataTemplate)value!;
		else if (dp == ContentProperty)
		{
			_content.Content = value!;
			_content.Visibility = value != null ? Visibility.Visible : Visibility.Collapsed;
		}
		else if (dp == TitleProperty || dp == MessageProperty || dp == SeverityProperty || dp == IsClosableProperty
			|| dp == IsIconVisibleProperty || dp == IconSourceProperty)
			Update();
	}

	void OnIsOpenChanged(bool open)
	{
		if (_reverting)
			return;
		if (!open)
		{
			var closing = new InfoBarClosingEventArgs(_reason);
			_closing?.Invoke(this, closing);
			if (closing.Cancel)
			{
				_reverting = true;
				try { IsOpen = true; }
				finally { _reverting = false; }
				return;
			}
		}
		Update();
		if (!open)
			_closed?.Invoke(this, new InfoBarClosedEventArgs(_reason));
	}

	void Update()
	{
		string name = Severity switch
		{
			InfoBarSeverity.Success => "Success",
			InfoBarSeverity.Warning => "Caution",
			InfoBarSeverity.Error => "Critical",
			_ => "Attention",
		};
		_frame.Visibility = IsOpen ? Visibility.Visible : Visibility.Collapsed;
		_frame.Background = FluentBrush.Get(this, "SystemFillColor" + name + "BackgroundBrush");
		_frame.BorderBrush = FluentBrush.Get(this, "CardStrokeColorDefaultBrush");
		UpdateIcon(name);
		_icon.Visibility = IsIconVisible ? Visibility.Visible : Visibility.Collapsed;
		_title.Text = Title;
		_title.Visibility = Title.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
		_message.Text = Message;
		_message.Margin = Title.Length > 0 ? new Thickness(12, 0, 0, 0) : new Thickness(0);
		_close.Visibility = IsClosable ? Visibility.Visible : Visibility.Collapsed;
	}
}
