using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Controls;

public partial class ContentDialog
{
	static readonly Dictionary<Window, ContentDialog> _openByWindow = new Dictionary<Window, ContentDialog>();

	TaskCompletionSource<ContentDialogResult>? _completion;
	OverlaySurface? _surface;
	WpfC.StackPanel? _body;
	WpfC.Border? _card;
	WpfC.TextBlock? _titleText;
	DialogButton? _primary;
	DialogButton? _secondary;
	DialogButton? _close;
	WpfC.Grid? _buttons;
	Window? _window;
	bool _busy;
	WpfC.Border? _titleSlot;
	FrameworkElement? _hostedTitle;
	WpfC.Panel? _homePanel;
	int _homeIndex;
	WpfInput.KeyEventHandler? _keyHandler;
	EventHandler? _windowClosed;

	/// <summary>True while the dialog is shown.</summary>
	internal bool IsShown => _surface != null;

	internal OverlaySurface? Surface => _surface;

	internal DialogButton? PrimaryButtonPeer => _primary;

	internal DialogButton? SecondaryButtonPeer => _secondary;

	internal DialogButton? CloseButtonPeer => _close;

	internal WpfC.Border? CardPeer => _card;

	public IAsyncOperation<ContentDialogResult> ShowAsync() => ShowAsync(ContentDialogPlacement.Popup);

	/// <summary>Shows the dialog; <paramref name="placement"/> is accepted, the dialog is always in the popup layer.</summary>
	public IAsyncOperation<ContentDialogResult> ShowAsync(ContentDialogPlacement placement)
	{
		var xamlRoot = XamlRoot;
#if GTK4_UWP
		// A UWP dialog needs no XamlRoot: it shows in the current view.
		xamlRoot ??= Microsoft.UI.Xaml.Window.Current?.Content?.XamlRoot;
#endif
		if (xamlRoot == null)
			throw new InvalidOperationException(
				"The dialog has no XamlRoot: set ContentDialog.XamlRoot (for example to the XamlRoot of an element "
				+ "in the window) before ShowAsync.");
		if (_completion != null)
			throw new InvalidOperationException("The dialog is already shown.");
		var window = xamlRoot.Window;
		if (_openByWindow.ContainsKey(window))
			throw new InvalidOperationException("Only a single ContentDialog can be open at any time.");

		_window = window;
		_openByWindow[window] = this;
		_completion = new TaskCompletionSource<ContentDialogResult>();
		var theme = DialogTheme(window.Content);
		BuildCard(theme);
		var smoke = OverlaySurface.ThemeBrush("SmokeFillColorDefaultBrush", theme, WpfMedia.Brushes.Transparent);
		_surface = new OverlaySurface(window, smoke, null) { Owner = this };
		_surface.Show(_card!, null);
		_keyHandler = OnWindowKeyDown;
		window.Peer.AddHandler(Wpf.UIElement.KeyDownEvent, _keyHandler);
		_windowClosed = (s, e) => FinishClose(ContentDialogResult.None);
		window.Peer.Closed += _windowClosed;
		RefreshChrome();
		_opened?.Invoke(this, new ContentDialogOpenedEventArgs());
		FocusDefaultButton();
		_surface.EnsureFocusInside();
		return global::Windows.Foundation.Async.FromTask(_completion.Task);
	}

	/// <summary>Closes the dialog with <see cref="ContentDialogResult.None"/> (Closing can cancel it).</summary>
	public void Hide() => RequestClose(ContentDialogResult.None);

	/// <summary>Presses a button as a click on it would (tests drive the dialog through this).</summary>
	internal void ClickButton(ContentDialogButton button)
	{
		var peer = button switch
		{
			ContentDialogButton.Primary => _primary,
			ContentDialogButton.Secondary => _secondary,
			ContentDialogButton.Close => _close,
			_ => null,
		};
		peer?.PerformClick();
	}

	void BuildCard(ElementTheme theme)
	{
		_titleText = new WpfC.TextBlock
		{
			FontSize = 20,
			FontWeight = Wpf.FontWeights.SemiBold,
			TextWrapping = Wpf.TextWrapping.Wrap,
			Margin = new Wpf.Thickness(0, 0, 0, 12),
		};
		_body = new WpfC.StackPanel { Margin = new Wpf.Thickness(24) };
		_titleSlot = new WpfC.Border { Margin = new Wpf.Thickness(0, 0, 0, 12), Visibility = Wpf.Visibility.Collapsed };
		_body.Children.Add(_titleText);
		_body.Children.Add(_titleSlot);
		TakeOutOfTree();
		// The dialog itself is not a tab stop; Tab visits its buttons and content.
		Peer.Focusable = false;
		_body.Children.Add(Peer);

		_primary = NewButton(ContentDialogButton.Primary);
		_secondary = NewButton(ContentDialogButton.Secondary);
		_close = NewButton(ContentDialogButton.Close);
		_buttons = new WpfC.Grid { Margin = new Wpf.Thickness(20, 24, 20, 24) };
		for (int i = 0; i < 3; i++)
			_buttons.ColumnDefinitions.Add(new WpfC.ColumnDefinition());
		WpfC.Grid.SetColumn(_primary, 0);
		WpfC.Grid.SetColumn(_secondary, 1);
		WpfC.Grid.SetColumn(_close, 2);
		_buttons.Children.Add(_primary);
		_buttons.Children.Add(_secondary);
		_buttons.Children.Add(_close);

		var footer = new WpfC.Border
		{
			Background = OverlaySurface.ThemeBrush("SolidBackgroundFillColorSecondaryBrush", theme),
			Child = _buttons,
		};
		var layout = new WpfC.Grid();
		layout.RowDefinitions.Add(new WpfC.RowDefinition { Height = new Wpf.GridLength(1, Wpf.GridUnitType.Star) });
		layout.RowDefinitions.Add(new WpfC.RowDefinition { Height = Wpf.GridLength.Auto });
		WpfC.Grid.SetRow(footer, 1);
		// Tall content scrolls instead of pushing the buttons out of the window.
		var scroller = new WpfC.ScrollViewer
		{
			VerticalScrollBarVisibility = WpfC.ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = WpfC.ScrollBarVisibility.Disabled,
			Content = _body,
			Focusable = false,
		};
		// Short content takes its natural height; the card's MaxHeight caps it and then the body scrolls.
		if (scroller.Widget is Gtk.ScrolledWindow scrolled)
		{
			scrolled.PropagateNaturalHeight = true;
			scrolled.PropagateNaturalWidth = false;
		}
		layout.Children.Add(scroller);
		layout.Children.Add(footer);

		_card = new WpfC.Border
		{
			Background = OverlaySurface.ThemeBrush("SolidBackgroundFillColorBaseBrush", theme),
			BorderBrush = OverlaySurface.ThemeBrush("SurfaceStrokeColorFlyoutBrush", theme),
			BorderThickness = new Wpf.Thickness(1),
			CornerRadius = new Wpf.CornerRadius(8),
			MinWidth = 320,
			MaxWidth = FullSizeDesired ? 1000 : 548,
			MaxHeight = 756,
			MinHeight = FullSizeDesired ? global::System.Math.Min(756, global::System.Math.Max(0, (_window?.OverlaySize.Height ?? 756) - 48)) : 0,
			Child = layout,
		};
		_card.SetValue(global::System.Windows.Documents.TextElement.ForegroundProperty, ThemeResources.TextBrush(theme));
	}

	DialogButton NewButton(ContentDialogButton which)
	{
		var button = new DialogButton { Margin = new Wpf.Thickness(4, 0, 4, 0) };
		button.Click += (s, e) => OnButton(which);
		return button;
	}

	/// <summary>Pushes the text, visibility, enabled state and default emphasis to the chrome while it exists.</summary>
	void RefreshChrome()
	{
		if (_card == null)
			return;
		var title = Title;
		var templated = TemplatedTitle(title);
		HostTitleElement(templated ?? title as FrameworkElement);
		if (templated != null)
			_titleText!.Visibility = Wpf.Visibility.Collapsed;
		else if (title is string text && text.Length > 0)
		{
			_titleText!.Text = text;
			_titleText.Visibility = Wpf.Visibility.Visible;
		}
		else if (title != null && title is not UIElement && title is not string)
		{
			_titleText!.Text = title.ToString() ?? string.Empty;
			_titleText.Visibility = Wpf.Visibility.Visible;
		}
		else
			_titleText!.Visibility = Wpf.Visibility.Collapsed;
		_titleSlot!.Visibility = _hostedTitle != null ? Wpf.Visibility.Visible : Wpf.Visibility.Collapsed;
		ClearButtonStyles();
		Configure(_primary!, PrimaryButtonText, IsPrimaryButtonEnabled, ContentDialogButton.Primary);
		Configure(_secondary!, SecondaryButtonText, IsSecondaryButtonEnabled, ContentDialogButton.Secondary);
		Configure(_close!, CloseButtonText, true, ContentDialogButton.Close);
		var theme = DialogTheme(_window?.Content);
		foreach (var (button, which) in new[]
			{ (_primary!, ContentDialogButton.Primary), (_secondary!, ContentDialogButton.Secondary),
				(_close!, ContentDialogButton.Close) })
		{
			bool isDefault = DefaultButton == which;
			if (isDefault)
			{
				button.Background = OverlaySurface.ThemeBrush("AccentFillColorDefaultBrush", theme)!;
				button.Foreground = OverlaySurface.ThemeBrush("TextOnAccentFillColorPrimaryBrush", theme)!;
			}
			else
			{
				button.ClearValue(WpfC.Control.BackgroundProperty);
				button.ClearValue(WpfC.Control.ForegroundProperty);
			}
		}
		ApplyButtonStyles();
	}

	static void Configure(DialogButton button, string? text, bool enabled, ContentDialogButton which)
	{
		bool has = !string.IsNullOrEmpty(text);
		button.Content = text ?? string.Empty;
		button.Visibility = has ? Wpf.Visibility.Visible : Wpf.Visibility.Collapsed;
		button.IsEnabled = enabled;
	}

	void FocusDefaultButton()
	{
		var target = DefaultButton switch
		{
			ContentDialogButton.Primary => _primary,
			ContentDialogButton.Secondary => _secondary,
			ContentDialogButton.Close => _close,
			_ => null,
		};
		if (target != null && target.Visibility == Wpf.Visibility.Visible && target.IsEnabled)
			target.Focus();
	}

	/// <summary>
	/// A dialog declared in a page's tree is not drawn inline: it is taken out of its parent while shown (its content
	/// goes into the card) and put back, collapsed, when it closes.
	/// </summary>
	void TakeOutOfTree()
	{
		_homePanel = Wpf.Media.VisualTreeHelper.GetParent(Peer) as WpfC.Panel;
		if (_homePanel != null)
		{
			_homeIndex = _homePanel.Children.IndexOf(Peer);
			_homePanel.Children.Remove(Peer);
		}
		Peer.Visibility = Visibility.ToWpf();
	}

	void PutBackInTree()
	{
		Peer.Visibility = Wpf.Visibility.Collapsed;
		var panel = _homePanel;
		_homePanel = null;
		if (panel != null)
			panel.Children.Insert(Math.Min(_homeIndex, panel.Children.Count), Peer);
	}

	/// <summary>Hosts an element title in the title slot (null releases the previous one).</summary>
	void HostTitleElement(FrameworkElement? title)
	{
		if (ReferenceEquals(_hostedTitle, title))
			return;
		if (_hostedTitle != null)
		{
			_titleSlot!.Child = null;
			_hostedTitle.SetParentCore(null);
		}
		_hostedTitle = title;
		if (title != null)
		{
			_titleSlot!.Child = title.Peer;
			title.SetParentCore(this);
		}
	}

	/// <summary>A focused button of the dialog presses itself on Enter; the default-button route must not press twice.</summary>
	bool IsButtonInCard(object? source)
	{
		if (source is not global::System.Windows.Controls.Primitives.ButtonBase button)
			return false;
		for (Wpf.DependencyObject? node = button; node != null; node = WpfMedia.VisualTreeHelper.GetParent(node))
			if (ReferenceEquals(node, _card))
				return true;
		return false;
	}

	void OnWindowKeyDown(object sender, WpfInput.KeyEventArgs e)
	{
		if (e.Handled || _card == null || _window == null || !_window.IsTopOverlay(_card))
			return;
		if (e.Key == WpfInput.Key.Escape)
		{
			e.Handled = true;
			if (!string.IsNullOrEmpty(CloseButtonText))
				OnButton(ContentDialogButton.Close);
			else
				RequestClose(ContentDialogResult.None);
		}
		else if (e.Key == WpfInput.Key.Enter && DefaultButton != ContentDialogButton.None
			&& !IsButtonInCard(e.OriginalSource))
		{
			e.Handled = true;
			var button = DefaultButton;
			bool usable = button switch
			{
				ContentDialogButton.Primary => IsPrimaryButtonEnabled && !string.IsNullOrEmpty(PrimaryButtonText),
				ContentDialogButton.Secondary => IsSecondaryButtonEnabled && !string.IsNullOrEmpty(SecondaryButtonText),
				_ => !string.IsNullOrEmpty(CloseButtonText),
			};
			if (usable)
				OnButton(button);
		}
	}

	void OnButton(ContentDialogButton which)
	{
		if (_surface == null || _busy)
			return;
		_busy = true;
		var tracker = new DeferralTracker();
		var args = new ContentDialogButtonClickEventArgs(tracker);
		var handler = which switch
		{
			ContentDialogButton.Primary => _primaryClick,
			ContentDialogButton.Secondary => _secondaryClick,
			_ => _closeClick,
		};
		RaiseGuarded(tracker, () => handler?.Invoke(this, args), () =>
		{
			_busy = false;
			if (args.Cancel)
				return;
			Execute(which);
			RequestClose(which switch
			{
				ContentDialogButton.Primary => ContentDialogResult.Primary,
				ContentDialogButton.Secondary => ContentDialogResult.Secondary,
				_ => ContentDialogResult.None,
			});
		});
	}

	/// <summary>Raises through the tracker; a handler that throws must not leave the dialog busy for good.</summary>
	void RaiseGuarded(DeferralTracker tracker, Action raise, Action next)
	{
		try
		{
			tracker.Raise(raise, next);
		}
		catch
		{
			_busy = false;
			throw;
		}
	}

	void Execute(ContentDialogButton which)
	{
		ICommand? command;
		object? parameter;
		switch (which)
		{
			case ContentDialogButton.Primary:
				command = PrimaryButtonCommand;
				parameter = PrimaryButtonCommandParameter;
				break;
			case ContentDialogButton.Secondary:
				command = SecondaryButtonCommand;
				parameter = SecondaryButtonCommandParameter;
				break;
			default:
				command = CloseButtonCommand;
				parameter = CloseButtonCommandParameter;
				break;
		}
		if (command != null && command.CanExecute(parameter))
			command.Execute(parameter);
	}

	void RequestClose(ContentDialogResult result)
	{
		if (_surface == null || _busy)
			return;
		_busy = true;
		var tracker = new DeferralTracker();
		var args = new ContentDialogClosingEventArgs(tracker, result);
		RaiseGuarded(tracker, () => _closing?.Invoke(this, args), () =>
		{
			_busy = false;
			if (!args.Cancel)
				FinishClose(result);
		});
	}

	void FinishClose(ContentDialogResult result)
	{
		var surface = _surface;
		var completion = _completion;
		if (surface == null || completion == null)
			return;
		_surface = null;
		_completion = null;
		surface.Close();
		if (_window != null)
		{
			if (_keyHandler != null)
				_window.Peer.RemoveHandler(Wpf.UIElement.KeyDownEvent, _keyHandler);
			if (_windowClosed != null)
				_window.Peer.Closed -= _windowClosed;
		}
		_keyHandler = null;
		_windowClosed = null;
		_body?.Children.Remove(Peer);
		HostTitleElement(null);
		PutBackInTree();
		if (_window != null)
			_openByWindow.Remove(_window);
		_window = null;
		_card = null;
		_closed?.Invoke(this, new ContentDialogClosedEventArgs(result));
		completion.SetResult(result);
	}
}


/// <summary>A dialog button that can be pressed from code the way a click presses it.</summary>
sealed class DialogButton : global::System.Windows.Controls.Button
{
	public void PerformClick() => OnClick();
}
