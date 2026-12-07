using System;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Core;
using Windows.Foundation;
using Windows.Graphics.Display;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml.Controls;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfMedia = System.Windows.Media;
using WpfShell = System.Windows.Shell;

namespace Windows.UI.Xaml;

// The shell of a view: ApplicationView, the title bar, the system back button and DisplayInformation, all over the one
// GTK toplevel of the window.
public sealed partial class Window
{
	internal const double CaptionButtonWidth = 46;
	internal const int StandardCaptionHeight = 32;

	static int _shellClassCounter;

	ApplicationView? _applicationView;
	CoreApplicationViewTitleBar? _coreTitleBar;
	SystemNavigationManager? _navigationManager;
	DisplayInformation? _displayInformation;
	bool _launchApplied;
	bool _extends;
	WpfC.Grid? _host;
	WpfC.StackPanel? _captionButtons;
	WpfC.Button? _maximizeButton;
	WpfShell.WindowChrome? _chrome;
	string? _shellClass;
	Gtk.CssProvider? _colorProvider;

	internal ApplicationView ApplicationView => _applicationView ??= new ApplicationView(this);

	internal CoreApplicationViewTitleBar CoreTitleBar => _coreTitleBar ??= new CoreApplicationViewTitleBar(this);

	internal SystemNavigationManager NavigationManager => _navigationManager ??= new SystemNavigationManager(this);

	internal DisplayInformation DisplayInformation => _displayInformation ??= new DisplayInformation(this);

	void InitShell()
	{
		_peer.SizeChanged += (s, e) =>
		{
			_applicationView?.RaiseVisibleBoundsChanged();
			_coreTitleBar?.RaiseLayoutMetricsChanged();
		};
		_peer.Closed += (s, e) => _applicationView?.RaiseConsolidated(true);
		ApplyManifestIcon();
		ApplyTitle();
	}

	/// <summary>The window title: the view's title, else the display name of the package manifest.</summary>
	internal void ApplyTitle()
	{
		var title = _applicationView?.Title;
		if (string.IsNullOrEmpty(title))
			title = AppIdentity.Current.Manifest?.DisplayName ?? string.Empty;
		Title = title!;
	}

	// UWP has no window icon API: the icon is the app's, from the manifest (Square44x44Logo), when it names a file.
	void ApplyManifestIcon()
	{
		try
		{
			var manifest = AppIdentity.Current.Manifest;
			var file = manifest?.ResolveAsset(manifest.Square44x44Logo);
			if (file != null)
				_peer.Icon = new WpfMedia.Imaging.BitmapImage(new Uri(file));
		}
		catch (Exception)
		{
			// An unreadable image leaves the default icon.
		}
	}

	// ApplicationView.PreferredLaunch* are read when the window is first shown.
	void ApplyLaunchPreferences()
	{
		if (_launchApplied)
			return;
		_launchApplied = true;
		switch (ApplicationView.PreferredLaunchWindowingMode)
		{
			case ApplicationViewWindowingMode.PreferredLaunchViewSize:
				var size = ApplicationView.PreferredLaunchViewSize;
				if (size.Width > 0 && size.Height > 0)
				{
					_peer.Width = size.Width;
					_peer.Height = size.Height;
				}
				break;
			case ApplicationViewWindowingMode.FullScreen:
				ApplicationView.TryEnterFullScreenMode();
				break;
			case ApplicationViewWindowingMode.Maximized:
				_peer.WindowState = Wpf.WindowState.Maximized;
				break;
		}
	}

	internal void SetFullScreen(bool on)
	{
		if (_peer.Widget is Gtk.Window window)
		{
			if (on)
				window.Fullscreen();
			else
				window.Unfullscreen();
		}
		_coreTitleBar?.RaiseIsVisibleChanged();
	}

	internal bool ResizeView(Size size)
	{
		if (_peer.WindowState == Wpf.WindowState.Maximized)
			return false;
		_peer.Width = size.Width;
		_peer.Height = size.Height;
		// The GTK 4 Windows backend resizes a mapped window only for a size request plus a default size.
		if (_peer.Widget is Gtk.Window window)
		{
			int w = (int)size.Width - Wpf.Window.FrameWidth, h = (int)size.Height - Wpf.Window.FrameHeight;
			window.SetDefaultSize(w, h);
			window.SetSizeRequest(w, h);
		}
		return true;
	}

	internal void SetMinSize(Size size)
	{
		_peer.MinWidth = Math.Max(0, size.Width);
		_peer.MinHeight = Math.Max(0, size.Height);
	}

	internal void ApplyBackButton(bool visible, bool enabled)
	{
		_ = _peer.Widget; // the header bar exists once the toplevel does
		_peer.SetBackButton(visible, enabled, NavigationManager.RaiseBackRequested);
	}

	// The header bar takes the colours through a CSS provider scoped by a class of this window.
	internal void ApplyTitleBarColors(ApplicationViewTitleBar bar)
	{
		if (_peer.Widget is not Gtk.Window window || Gdk.Display.Default is not { } display)
			return;
		if (_shellClass == null)
		{
			_shellClass = "uwp-view-" + global::System.Threading.Interlocked.Increment(ref _shellClassCounter);
			window.AddCssClass(_shellClass);
		}
		if (_colorProvider != null)
			Gtk.StyleContext.RemoveProviderForDisplay(display, _colorProvider);
		_colorProvider = new Gtk.CssProvider();
		_colorProvider.LoadFromData(bar.ToCss(_shellClass));
		// Above the caption's own style (priority 800).
		Gtk.StyleContext.AddProviderForDisplay(display, _colorProvider, 850);
	}

	internal bool ExtendsContentIntoTitleBar
	{
		get => _extends;
		set
		{
			if (_extends == value)
				return;
			_extends = value;
			AttachContent();
			RefreshCaption();
			_coreTitleBar?.RaiseLayoutMetricsChanged();
		}
	}

	/// <summary>The width the caption buttons take at the right edge while content extends into the title bar.</summary>
	internal int CaptionButtonsInset => _extends ? (int)(3 * CaptionButtonWidth) : 0;

	/// <summary>The height of the title bar strip: the element given to SetTitleBar, else the standard 32.</summary>
	internal int CaptionHeight
	{
		get
		{
			double height = _titleBar?.Peer.ActualHeight ?? 0;
			return height >= 1 ? (int)Math.Round(height) : StandardCaptionHeight;
		}
	}

	/// <summary>Names the element that is the title bar: its area drags the window while the view extends into it.</summary>
	public void SetTitleBar(UIElement value)
	{
		if (_titleBar != null)
			_titleBar.Peer.SizeChanged -= OnTitleBarSizeChanged;
		_titleBar = value;
		if (_titleBar != null)
			_titleBar.Peer.SizeChanged += OnTitleBarSizeChanged;
		RefreshCaption();
	}

	void OnTitleBarSizeChanged(object sender, Wpf.SizeChangedEventArgs e)
	{
		RefreshCaption();
		_coreTitleBar?.RaiseLayoutMetricsChanged();
	}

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
		var minimize = CaptionButton("─", () => _peer.WindowState = Wpf.WindowState.Minimized);
		_maximizeButton = CaptionButton("□", ToggleMaximize);
		var close = CaptionButton("✕", () => _peer.Close());
		_captionButtons = new WpfC.StackPanel
		{
			Orientation = WpfC.Orientation.Horizontal,
			HorizontalAlignment = Wpf.HorizontalAlignment.Right,
			VerticalAlignment = Wpf.VerticalAlignment.Top,
		};
		_captionButtons.Children.Add(minimize);
		_captionButtons.Children.Add(_maximizeButton);
		_captionButtons.Children.Add(close);
		_peer.StateChanged += (s, e) =>
			_maximizeButton.Content = _peer.WindowState == Wpf.WindowState.Maximized ? "❐" : "□";
		return new WpfC.Grid();
	}

	static WpfC.Button CaptionButton(string glyph, Action click)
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
		return button;
	}

	void ToggleMaximize() => _peer.WindowState =
		_peer.WindowState == Wpf.WindowState.Maximized ? Wpf.WindowState.Normal : Wpf.WindowState.Maximized;

	/// <summary>Applies the title bar state: the chrome caption, the caption buttons and the passthrough controls.</summary>
	void RefreshCaption()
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
		var bar = ApplicationView.TitleBar;
		foreach (WpfC.Button button in _captionButtons!.Children)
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
		WpfShell.WindowChrome.SetIsHitTestVisibleInChrome(element.Peer, element is Control);
		foreach (var child in element.LogicalChildren)
			if (child is UIElement e)
				MarkInteractive(e);
	}
}
