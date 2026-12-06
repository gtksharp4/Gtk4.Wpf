using System;
using System.Numerics;
using Microsoft.UI.Xaml;
using global::Windows.Foundation;
using global::Windows.Graphics;

namespace Microsoft.UI.Content;

/// <summary>
/// Converts between the local coordinates of content (device-independent pixels of the island) and screen pixels.
/// The screen origin of a window is its <c>AppWindow.Position</c>, which GTK 4 on X11, Wayland and macOS cannot read:
/// there it is the last position given to <c>AppWindow.Move</c>, or the origin. GTK reports no window frame, so the
/// client area starts at the window position.
/// </summary>
public class ContentCoordinateConverter
{
	readonly Func<(Window? Window, Matrix4x4 LocalToClient)> _source;

	internal ContentCoordinateConverter(Func<(Window? Window, Matrix4x4 LocalToClient)> source)
	{
		_source = source;
	}

	/// <summary>The converter of the client area of a window.</summary>
	public static ContentCoordinateConverter CreateForWindowId(WindowId windowId)
	{
		var window = Microsoft.UI.Windowing.AppWindow.WindowOf(windowId);
		if (window == null)
			throw new ArgumentException("No window has this id.", nameof(windowId));
		return new ContentCoordinateConverter(() => (window, Matrix4x4.Identity));
	}

	public PointInt32 ConvertLocalToScreen(Point localPoint) =>
		ToScreen(localPoint, ContentCoordinateRoundingMode.Auto);

	public PointInt32[] ConvertLocalToScreen(Point[] localPoints) =>
		ConvertLocalToScreen(localPoints, ContentCoordinateRoundingMode.Auto);

	public PointInt32[] ConvertLocalToScreen(Point[] localPoints, ContentCoordinateRoundingMode roundingMode)
	{
		if (localPoints == null)
			throw new ArgumentNullException(nameof(localPoints));
		var result = new PointInt32[localPoints.Length];
		for (int i = 0; i < result.Length; i++)
			result[i] = ToScreen(localPoints[i], roundingMode);
		return result;
	}

	/// <summary>The smallest whole-pixel rectangle that covers the converted rectangle.</summary>
	public RectInt32 ConvertLocalToScreen(Rect localRect)
	{
		var (min, max) = Bounds(localRect.X, localRect.Y, localRect.Right, localRect.Bottom, Forward());
		int left = (int)Math.Floor(min.X);
		int top = (int)Math.Floor(min.Y);
		return new RectInt32(left, top, (int)Math.Ceiling(max.X) - left, (int)Math.Ceiling(max.Y) - top);
	}

	public Point ConvertScreenToLocal(PointInt32 screenPoint) => ToLocal(screenPoint.X, screenPoint.Y, Backward());

	public Point[] ConvertScreenToLocal(PointInt32[] screenPoints)
	{
		if (screenPoints == null)
			throw new ArgumentNullException(nameof(screenPoints));
		var back = Backward();
		var result = new Point[screenPoints.Length];
		for (int i = 0; i < result.Length; i++)
			result[i] = ToLocal(screenPoints[i].X, screenPoints[i].Y, back);
		return result;
	}

	public Rect ConvertScreenToLocal(RectInt32 screenRect)
	{
		var back = Backward();
		var a = ToLocal(screenRect.X, screenRect.Y, back);
		var b = ToLocal(screenRect.X + screenRect.Width, screenRect.Y, back);
		var c = ToLocal(screenRect.X, screenRect.Y + screenRect.Height, back);
		var d = ToLocal(screenRect.X + screenRect.Width, screenRect.Y + screenRect.Height, back);
		double left = Math.Min(Math.Min(a.X, b.X), Math.Min(c.X, d.X));
		double top = Math.Min(Math.Min(a.Y, b.Y), Math.Min(c.Y, d.Y));
		double right = Math.Max(Math.Max(a.X, b.X), Math.Max(c.X, d.X));
		double bottom = Math.Max(Math.Max(a.Y, b.Y), Math.Max(c.Y, d.Y));
		return new Rect(left, top, right - left, bottom - top);
	}

	// The conversion in effect: local -> client by the island matrix, client -> screen by scale and window origin.
	(Matrix4x4 Matrix, double Scale, double OriginX, double OriginY) Forward()
	{
		var (window, matrix) = _source();
		if (window == null)
			throw new InvalidOperationException("The content is not connected to a window.");
		var position = window.AppWindow.Position;
		return (matrix, window.DisplayScale, position.X, position.Y);
	}

	(Matrix4x4 Inverse, double Scale, double OriginX, double OriginY) Backward()
	{
		var (matrix, scale, x, y) = Forward();
		if (!Matrix4x4.Invert(matrix, out var inverse))
			throw new InvalidOperationException("The transform of the content cannot be inverted.");
		return (inverse, scale, x, y);
	}

	static (Vector2 Min, Vector2 Max) Bounds(
		double left, double top, double right, double bottom, (Matrix4x4 Matrix, double Scale, double X, double Y) f)
	{
		var corners = new[]
		{
			Screen(left, top, f), Screen(right, top, f), Screen(left, bottom, f), Screen(right, bottom, f),
		};
		var min = corners[0];
		var max = corners[0];
		foreach (var c in corners)
		{
			min = Vector2.Min(min, c);
			max = Vector2.Max(max, c);
		}
		return (min, max);
	}

	static Vector2 Screen(double x, double y, (Matrix4x4 Matrix, double Scale, double X, double Y) f)
	{
		var client = Vector2.Transform(new Vector2((float)x, (float)y), f.Matrix);
		return new Vector2((float)(f.X + client.X * f.Scale), (float)(f.Y + client.Y * f.Scale));
	}

	PointInt32 ToScreen(Point local, ContentCoordinateRoundingMode mode)
	{
		var s = Screen(local.X, local.Y, Forward());
		return new PointInt32(RoundTo(s.X, mode), RoundTo(s.Y, mode));
	}

	static Point ToLocal(double screenX, double screenY, (Matrix4x4 Inverse, double Scale, double X, double Y) b)
	{
		var client = new Vector2((float)((screenX - b.X) / b.Scale), (float)((screenY - b.Y) / b.Scale));
		var local = Vector2.Transform(client, b.Inverse);
		return new Point(local.X, local.Y);
	}

	static int RoundTo(double value, ContentCoordinateRoundingMode mode) => mode switch
	{
		ContentCoordinateRoundingMode.Floor => (int)Math.Floor(value),
		ContentCoordinateRoundingMode.Ceiling => (int)Math.Ceiling(value),
		_ => (int)Math.Round(value, MidpointRounding.AwayFromZero),
	};
}
