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
		var theme = OverlaySurface.ThemeOf(window.Content);
		BuildCard(theme);
		var smoke = OverlaySurface.ThemeBrush("SmokeFillColorDefaultBrush", theme, WpfMedia.Brushes.Transparent);
		_surface = new OverlaySurface(window, smoke, null);
		_surface.Show(_card!, null);
		RefreshChrome();
		_opened?.Invoke(this, new ContentDialogOpenedEventArgs());
		FocusDefaultButton();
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
		_body.Children.Add(_titleText);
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
		layout.RowDefinitions.Add(new WpfC.RowDefinition { Height = Wpf.GridLength.Auto });
		layout.RowDefinitions.Add(new WpfC.RowDefinition { Height = Wpf.GridLength.Auto });
		WpfC.Grid.SetRow(footer, 1);
		layout.Children.Add(_body);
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
			Child = layout,
		};
		_card.SetValue(System.Windows.Documents.TextElement.ForegroundProperty, ThemeResources.TextBrush(theme));
		_card.KeyDown += OnCardKeyDown;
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
		if (title is string text && text.Length > 0)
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
		Configure(_primary!, PrimaryButtonText, IsPrimaryButtonEnabled, ContentDialogButton.Primary);
		Configure(_secondary!, SecondaryButtonText, IsSecondaryButtonEnabled, ContentDialogButton.Secondary);
		Configure(_close!, CloseButtonText, true, ContentDialogButton.Close);
		var theme = OverlaySurface.ThemeOf(_window?.Content);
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

	void OnCardKeyDown(object sender, WpfInput.KeyEventArgs e)
	{
		if (e.Handled)
			return;
		if (e.Key == WpfInput.Key.Escape)
		{
			e.Handled = true;
			if (!string.IsNullOrEmpty(CloseButtonText))
				OnButton(ContentDialogButton.Close);
			else
				RequestClose(ContentDialogResult.None);
		}
		else if (e.Key == WpfInput.Key.Enter && DefaultButton != ContentDialogButton.None)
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
		tracker.Raise(() => handler?.Invoke(this, args), () =>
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
		tracker.Raise(() => _closing?.Invoke(this, args), () =>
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
		_body?.Children.Remove(Peer);
		if (_window != null)
			_openByWindow.Remove(_window);
		_window = null;
		_card = null;
		_closed?.Invoke(this, new ContentDialogClosedEventArgs(result));
		completion.SetResult(result);
	}
}

/// <summary>A dialog button that can be pressed from code the way a click presses it.</summary>
sealed class DialogButton : System.Windows.Controls.Button
{
	public void PerformClick() => OnClick();
}
