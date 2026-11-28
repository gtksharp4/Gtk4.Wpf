namespace System.Windows;

/// <summary>
/// The DPI scale of a visual: <c>DpiScaleX</c>/<c>DpiScaleY</c> are 1.0 at 96 DPI, so a device-independent pixel is
/// <see cref="PixelsPerDip"/> device pixels. Mirrors <c>System.Windows.DpiScale</c> (PresentationCore).
/// </summary>
public struct DpiScale
{
	const double DefaultDpi = 96.0;

	/// <summary>Creates a scale from the ratios to 96 DPI on each axis.</summary>
	public DpiScale(double dpiScaleX, double dpiScaleY)
	{
		DpiScaleX = dpiScaleX;
		DpiScaleY = dpiScaleY;
	}

	/// <summary>The horizontal ratio to 96 DPI.</summary>
	public double DpiScaleX { get; }

	/// <summary>The vertical ratio to 96 DPI.</summary>
	public double DpiScaleY { get; }

	/// <summary>Device pixels per device-independent pixel (WPF uses the vertical scale).</summary>
	public double PixelsPerDip => DpiScaleY;

	/// <summary>The horizontal DPI.</summary>
	public double PixelsPerInchX => DefaultDpi * DpiScaleX;

	/// <summary>The vertical DPI.</summary>
	public double PixelsPerInchY => DefaultDpi * DpiScaleY;
}
