using System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Controls;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfMedia = System.Windows.Media;
using WpfShell = System.Windows.Shell;

namespace Microsoft.UI.Xaml;

/// <summary>
/// A title bar drawn by the content. With <see cref="ExtendsContentIntoTitleBar"/> the native GTK decoration is
/// removed (a <c>WindowChrome</c> caption area of the engine), the strip at the top of the window drags it, and
/// minimise, maximise and close buttons are drawn over the top right corner of the content, as the system draws them
/// in WinUI. The caption buttons are flat and plain: no Fluent hover or pressed colours.
/// </summary>
public partial class Window
{
	internal const double CaptionButtonWidth = 46;
	internal const int StandardCaptionHeight = 32;
	internal const int TallCaptionHeight = 48;

	bool _extends;
	UIElement? _titleBar;
	WpfC.Grid? _host;
	WpfC.StackPanel? _captionButtons;
	WpfC.Button? _maximizeButton;
	WpfShell.WindowChrome? _chrome;

	public bool ExtendsContentIntoTitleBar
	{
		get => _extends;
		set
		{
			if (_extends == value)
				return;
			_extends = value;
			AttachContent();
			RefreshCaption();
		}
	}

	internal UIElement? TitleBarElement => _titleBar;

	/// <summary>The width the caption buttons take at the right edge while content extends into the title bar.</summary>
	internal int CaptionButtonsInset => _extends && CaptionHeight > 1 ? (int)(3 * CaptionButtonWidth) : 0;

	/// <summary>The height of the title bar strip.</summary>
	internal int CaptionHeight
	{
		get
		{
			switch (AppWindow.TitleBar.PreferredHeightOption)
			{
				case TitleBarHeightOption.Collapsed:
					return 0;
				case TitleBarHeightOption.Tall:
					return TallCaptionHeight;
			}
			double height = _titleBar?.Peer.ActualHeight ?? 0;
			return height >= 1 ? (int)Math.Round(height) : StandardCaptionHeight;
		}
	}

	/// <summary>Names the element that is the title bar: its area drags the window.</summary>
	public void SetTitleBar(UIElement titleBar)
	{
		if (_titleBar != null)
			_titleBar.Peer.SizeChanged -= OnTitleBarSizeChanged;
		_titleBar = titleBar;
		if (_titleBar != null)
			_titleBar.Peer.SizeChanged += OnTitleBarSizeChanged;
		RefreshCaption();
	}

	void OnTitleBarSizeChanged(object sender, Wpf.SizeChangedEventArgs e) => RefreshCaption();

	// The content goes into the window directly, or into a host that also carries the caption buttons.
	void AttachContent()
	{
		var content = _content?.Peer;
		ReleaseHostedContent();
		_host?.Children.Clear();
		if (_extends)
		{
			_host ??= BuildHost();
			if (content != null)
				_host.Children.Add(content);
			_host.Children.Add(_captionButtons!);
			SetHostedContent(_host);
		}
		else
			SetHostedContent(content);
	}

	WpfC.Grid BuildHost()
	{
		var minimize = CaptionButton("\u2500", () => _peer.WindowState = Wpf.WindowState.Minimized,
			global::Microsoft.UI.Input.NonClientRegionKind.Minimize);
		_maximizeButton = CaptionButton("\u25A1", ToggleMaximize,
			global::Microsoft.UI.Input.NonClientRegionKind.Maximize);
		var close = CaptionButton("\u2715", CloseByUser, global::Microsoft.UI.Input.NonClientRegionKind.Close);
		_captionButtons = new WpfC.StackPanel
		{
			Orientation = WpfC.Orientation.Horizontal,
			HorizontalAlignment = Wpf.HorizontalAlignment.Right,
			VerticalAlignment = Wpf.VerticalAlignment.Top,
		};
		_captionButtons.Children.Add(minimize);
		_captionButtons.Children.Add(_maximizeButton);
		_captionButtons.Children.Add(close);
		_peer.StateChanged += (s, e) => UpdateMaximizeGlyph();
		HookCaptionTap();
		return new WpfC.Grid();
	}

	WpfC.Button CaptionButton(string glyph, Action click, global::Microsoft.UI.Input.NonClientRegionKind kind)
	{
		var button = new WpfC.Button
		{
			Content = glyph,
			Width = CaptionButtonWidth,
			Focusable = false,
			BorderThickness = new Wpf.Thickness(0),
			Background = WpfMedia.Brushes.Transparent,
		};
		button.Click += (s, e) => click();
		WpfShell.WindowChrome.SetIsHitTestVisibleInChrome(button, true);
		HookNonClientButton(button, kind);
		return button;
	}

	void ToggleMaximize() => _peer.WindowState =
		_peer.WindowState == Wpf.WindowState.Maximized ? Wpf.WindowState.Normal : Wpf.WindowState.Maximized;

	void UpdateMaximizeGlyph()
	{
		if (_maximizeButton != null)
			_maximizeButton.Content = _peer.WindowState == Wpf.WindowState.Maximized ? "\u2750" : "\u25A1";
	}

	/// <summary>Applies the title bar state: the chrome caption, the caption buttons and the passthrough controls.</summary>
	internal void RefreshCaption()
	{
		if (!_extends)
		{
			if (_chrome != null)
			{
				WpfShell.WindowChrome.SetWindowChrome(_peer, null);
				_chrome = null;
			}
			return;
		}
		int height = CaptionHeight;
		if (_chrome == null)
		{
			_chrome = new WpfShell.WindowChrome { CaptionHeight = Math.Max(1, height) };
			WpfShell.WindowChrome.SetWindowChrome(_peer, _chrome);
		}
		else
			_chrome.CaptionHeight = Math.Max(1, height);
		var bar = AppWindow.TitleBar;
		_captionButtons!.Visibility = height > 0 ? Wpf.Visibility.Visible : Wpf.Visibility.Collapsed;
		foreach (WpfC.Button button in _captionButtons.Children)
		{
			button.Height = Math.Max(1, height);
			button.Background = bar.ButtonBackgroundColor is { } bg ? new WpfMedia.SolidColorBrush(ToWpf(bg))
				: WpfMedia.Brushes.Transparent;
			if (bar.ButtonForegroundColor is { } fg)
				button.Foreground = new WpfMedia.SolidColorBrush(ToWpf(fg));
			else
				button.ClearValue(WpfC.Control.ForegroundProperty);
		}
		if (_titleBar != null)
			MarkInteractive(_titleBar);
	}

	static WpfMedia.Color ToWpf(global::Windows.UI.Color c) => WpfMedia.Color.FromArgb(c.A, c.R, c.G, c.B);

	// Controls inside the title bar (a search box, buttons) keep their input instead of dragging the window.
	static void MarkInteractive(UIElement element)
	{
		if (TitleBar.GetIsDragRegion(element) is bool drag)
			WpfShell.WindowChrome.SetIsHitTestVisibleInChrome(element.Peer, !drag);
		else
			WpfShell.WindowChrome.SetIsHitTestVisibleInChrome(element.Peer, element is Control and not TitleBar);
		foreach (var child in element.LogicalChildren)
			if (child is UIElement e)
				MarkInteractive(e);
	}
}
