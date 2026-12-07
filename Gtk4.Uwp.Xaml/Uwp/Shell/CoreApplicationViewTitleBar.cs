using System;
using Windows.Foundation;
using Windows.UI.Xaml;

namespace Windows.ApplicationModel.Core;

/// <summary>
/// The title bar of a view. With <see cref="ExtendViewIntoTitleBar"/> the content reaches the top of the window, the
/// element given to <c>Window.SetTitleBar</c> drags it, and minimise, maximise and close buttons are drawn over the
/// top right corner (the same drawing as the WinUI layer).
/// </summary>
public sealed class CoreApplicationViewTitleBar
{
	readonly Window _window;
	TypedEventHandler<CoreApplicationViewTitleBar, object>? _isVisibleChanged;
	TypedEventHandler<CoreApplicationViewTitleBar, object>? _layoutMetricsChanged;

	internal CoreApplicationViewTitleBar(Window window)
	{
		_window = window;
	}

	public bool ExtendViewIntoTitleBar
	{
		get => _window.ExtendsContentIntoTitleBar;
		set => _window.ExtendsContentIntoTitleBar = value;
	}

	/// <summary>The title bar height: the element given to SetTitleBar, else the standard 32.</summary>
	public double Height => _window.CaptionHeight;

	public bool IsVisible => !_window.ApplicationView.IsFullScreenMode;

	public double SystemOverlayLeftInset => _window.BackButtonInset;

	/// <summary>The width the caption buttons take at the right edge while the view extends into the title bar.</summary>
	public double SystemOverlayRightInset => _window.CaptionButtonsInset;

	public event TypedEventHandler<CoreApplicationViewTitleBar, object> IsVisibleChanged
	{
		add => _isVisibleChanged += value;
		remove => _isVisibleChanged -= value;
	}

	public event TypedEventHandler<CoreApplicationViewTitleBar, object> LayoutMetricsChanged
	{
		add => _layoutMetricsChanged += value;
		remove => _layoutMetricsChanged -= value;
	}

	internal void RaiseIsVisibleChanged() => _isVisibleChanged?.Invoke(this, null!);

	internal void RaiseLayoutMetricsChanged() => _layoutMetricsChanged?.Invoke(this, null!);
}
