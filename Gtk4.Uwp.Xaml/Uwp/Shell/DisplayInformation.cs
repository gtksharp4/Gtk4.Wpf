using System;
using Windows.Foundation;
using Windows.UI.Xaml;
using Wpf = System.Windows;

namespace Windows.Graphics.Display;

[Flags]
public enum DisplayOrientations : uint
{
	None = 0,
	Landscape = 1,
	Portrait = 2,
	LandscapeFlipped = 4,
	PortraitFlipped = 8,
}

public enum ResolutionScale
{
	Invalid = 0,
	Scale100Percent = 100,
	Scale120Percent = 120,
	Scale125Percent = 125,
	Scale140Percent = 140,
	Scale150Percent = 150,
	Scale160Percent = 160,
	Scale175Percent = 175,
	Scale180Percent = 180,
	Scale200Percent = 200,
	Scale225Percent = 225,
	Scale250Percent = 250,
	Scale300Percent = 300,
	Scale350Percent = 350,
	Scale400Percent = 400,
	Scale450Percent = 450,
	Scale500Percent = 500,
}

/// <summary>
/// The display a view is on, from its GTK scale factor and the first GDK monitor. GTK scales windows by whole
/// factors only, so the scale is 100, 200, 300 percent and so on, and the DPI is 96 times that: the monitor's real
/// pixel density is not read. The orientation is the monitor's shape (landscape or portrait); rotation and the
/// auto-rotation preference are not tracked. Raised events: <see cref="DpiChanged"/> when the window's scale factor
/// changes.
/// </summary>
public sealed class DisplayInformation
{
	readonly Window _window;
	TypedEventHandler<DisplayInformation, object>? _dpiChanged;
	TypedEventHandler<DisplayInformation, object>? _orientationChanged;

	internal DisplayInformation(Window window)
	{
		_window = window;
		window.Peer.DpiChanged += (s, e) => _dpiChanged?.Invoke(this, null!);
	}

	public static DisplayInformation GetForCurrentView() =>
		(Window.Current ?? throw new InvalidOperationException("The calling thread has no view.")).DisplayInformation;

	/// <summary>Stored: the display never rotates here.</summary>
	public static DisplayOrientations AutoRotationPreferences { get; set; } = DisplayOrientations.None;

	double Scale => Wpf.Media.VisualTreeHelper.GetDpi(_window.Peer).DpiScaleX;

	public double RawPixelsPerViewPixel => Scale;

	public float LogicalDpi => (float)(96 * Scale);

	public float RawDpiX => LogicalDpi;

	public float RawDpiY => LogicalDpi;

	public ResolutionScale ResolutionScale
	{
		get
		{
			int percent = (int)Math.Round(Scale * 100);
			var best = ResolutionScale.Invalid;
			int bestDistance = int.MaxValue;
			foreach (ResolutionScale candidate in Enum.GetValues(typeof(ResolutionScale)))
			{
				if (candidate == ResolutionScale.Invalid)
					continue;
				int distance = Math.Abs((int)candidate - percent);
				if (distance < bestDistance)
				{
					best = candidate;
					bestDistance = distance;
				}
			}
			return best;
		}
	}

	public DisplayOrientations CurrentOrientation => NativeOrientation;

	public DisplayOrientations NativeOrientation
	{
		get
		{
			var (width, height) = Screen();
			return width >= height ? DisplayOrientations.Landscape : DisplayOrientations.Portrait;
		}
	}

	public uint ScreenWidthInRawPixels => (uint)Math.Round(Screen().Width * Scale);

	public uint ScreenHeightInRawPixels => (uint)Math.Round(Screen().Height * Scale);

	public bool StereoEnabled => false;

	public event TypedEventHandler<DisplayInformation, object> DpiChanged
	{
		add => _dpiChanged += value;
		remove => _dpiChanged -= value;
	}

	/// <summary>Declared for source compatibility: the orientation of a desktop display does not change here.</summary>
	public event TypedEventHandler<DisplayInformation, object> OrientationChanged
	{
		add => _orientationChanged += value;
		remove => _orientationChanged -= value;
	}

	// The first monitor's size in logical pixels (GTK 4 has no primary monitor).
	static (int Width, int Height) Screen()
	{
		try
		{
			var list = Gdk.Display.Default?.Monitors;
			if (list != null && list.NItems > 0 && list.GetObject(0) is Gdk.Monitor monitor)
			{
				var g = monitor.Geometry;
				return (g.Width, g.Height);
			}
		}
		catch (Exception)
		{
			// No display: report a landscape screen.
		}
		return (1920, 1080);
	}
}
