using System;
using Wpf = System.Windows;

namespace Microsoft.UI.Windowing;

/// <summary>The size of a compact overlay window when it is shown.</summary>
public enum CompactOverlaySize
{
	Small = 0,
	Medium = 1,
	Large = 2,
}

/// <summary>
/// A small window for picture-in-picture use. Windows keeps it on top of other windows; GTK 4 lets a client
/// request neither always-on-top nor a position, so here the presenter only does what GTK allows: it resizes the
/// window to <see cref="InitialSize"/> (Small 320 by 180, Medium 480 by 270, Large 640 by 360, 16:9 sizes chosen by
/// the layer, as the metadata gives none) and restores the previous size when another presenter replaces it. The
/// window is not kept on top. <see cref="InitialSize"/> set while attached resizes the window at once.
/// </summary>
public sealed class CompactOverlayPresenter : AppWindowPresenter
{
	CompactOverlaySize _initialSize = CompactOverlaySize.Medium;
	double _previousWidth = double.NaN;
	double _previousHeight = double.NaN;
	Wpf.ResizeMode _previousResize = Wpf.ResizeMode.CanResize;
	Wpf.WindowStyle _previousStyle = Wpf.WindowStyle.SingleBorderWindow;
	Wpf.WindowState _previousState = Wpf.WindowState.Normal;
	double _previousMinWidth, _previousMinHeight, _previousMaxWidth, _previousMaxHeight;

	CompactOverlayPresenter() : base(AppWindowPresenterKind.CompactOverlay)
	{
	}

	public static CompactOverlayPresenter Create() => new CompactOverlayPresenter();

	public CompactOverlaySize InitialSize
	{
		get => _initialSize;
		set
		{
			if (value < CompactOverlaySize.Small || value > CompactOverlaySize.Large)
				throw new ArgumentOutOfRangeException(nameof(value));
			_initialSize = value;
			Resize();
		}
	}

	internal static (int Width, int Height) PixelSize(CompactOverlaySize size) => size switch
	{
		CompactOverlaySize.Small => (320, 180),
		CompactOverlaySize.Large => (640, 360),
		_ => (480, 270),
	};

	internal override void OnAttached()
	{
		var peer = Peer;
		if (peer == null)
			return;
		_previousWidth = peer.Width;
		_previousHeight = peer.Height;
		_previousResize = peer.ResizeMode;
		_previousStyle = peer.WindowStyle;
		_previousState = peer.WindowState;
		_previousMinWidth = peer.MinWidth;
		_previousMinHeight = peer.MinHeight;
		_previousMaxWidth = peer.MaxWidth;
		_previousMaxHeight = peer.MaxHeight;
		peer.WindowState = Wpf.WindowState.Normal;
		peer.WindowStyle = Wpf.WindowStyle.SingleBorderWindow;
		peer.MinWidth = 0;
		peer.MinHeight = 0;
		peer.MaxWidth = double.PositiveInfinity;
		peer.MaxHeight = double.PositiveInfinity;
		peer.ResizeMode = Wpf.ResizeMode.CanMinimize;
		Resize();
	}

	internal override void OnDetached()
	{
		var peer = Peer;
		if (peer == null)
			return;
		peer.ResizeMode = _previousResize;
		peer.WindowStyle = _previousStyle;
		peer.MinWidth = _previousMinWidth;
		peer.MinHeight = _previousMinHeight;
		peer.MaxWidth = _previousMaxWidth;
		peer.MaxHeight = _previousMaxHeight;
		if (!double.IsNaN(_previousWidth))
			peer.Width = _previousWidth;
		if (!double.IsNaN(_previousHeight))
			peer.Height = _previousHeight;
		peer.WindowState = _previousState;
	}

	void Resize()
	{
		var peer = Peer;
		if (peer == null)
			return;
		var (width, height) = PixelSize(_initialSize);
		peer.Width = width;
		peer.Height = height;
	}
}
