using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Graphics.DirectX;
using global::Windows.Foundation;
using global::Windows.Graphics;

namespace Microsoft.UI.Composition;

/// <summary>Implemented by an object that stands for another surface (the real one is what gets drawn).</summary>
public interface ICompositionSurfaceFacade
{
	ICompositionSurface GetRealSurface();
}

/// <summary>
/// A surface of pixels the application draws, backed by a Cairo image (32 bits per pixel, premultiplied alpha, whatever
/// <see cref="PixelFormat"/> and <see cref="AlphaMode"/> say: both are kept and reported as given). A
/// <see cref="CompositionSurfaceBrush"/> draws it. Fallback: Windows draws into it with <c>BeginDraw</c> of the
/// Composition interop (<c>ICompositionDrawingSurfaceInterop</c>) or Win2D's <c>CanvasComposition</c>; neither exists on
/// GTK, so the surface has no public way to put pixels in, and nothing creates one for an application: the layer's own
/// code (and its tests) draw through internal members. <see cref="Resize"/> keeps the overlapping part of the old
/// content; the pixels a scroll exposes keep their old value (the real surface leaves them undefined). One image backs
/// the surface, so a size beyond 8192 pixels on a side or 16 million pixels in all throws
/// <see cref="ArgumentOutOfRangeException"/> (as does <see cref="Resize"/>).
/// </summary>
public class CompositionDrawingSurface : CompositionObject, ICompositionSurface
{
	/// <summary>The largest side of the backing image, and its pixel budget (64 MB at 32 bits per pixel).</summary>
	internal const int MaxSide = 8192;

	internal const long MaxPixels = 16_000_000;

	Cairo.ImageSurface _image;

	internal CompositionDrawingSurface(Compositor compositor, SizeInt32 size, DirectXPixelFormat pixelFormat,
		DirectXAlphaMode alphaMode) : base(compositor)
	{
		CheckSize(size.Width, size.Height, nameof(size));
		PixelFormat = pixelFormat;
		AlphaMode = alphaMode;
		_image = Create(size.Width, size.Height);
	}

	public DirectXAlphaMode AlphaMode { get; }

	public DirectXPixelFormat PixelFormat { get; }

	public Size Size => new Size(_image.Width, _image.Height);

	public SizeInt32 SizeInt32 => new SizeInt32(_image.Width, _image.Height);

	internal event Action? PixelsChanged;


	/// <summary>A negative size, or one beyond the cap, is refused: one Cairo image backs the whole surface.</summary>
	static void CheckSize(int width, int height, string parameter)
	{
		if (width < 0 || height < 0 || width > MaxSide || height > MaxSide || (long)width * height > MaxPixels)
			throw new ArgumentOutOfRangeException(parameter,
				"A drawing surface is at most " + MaxSide + " pixels on a side and " + MaxPixels + " in all.");
	}

	static Cairo.ImageSurface Create(int width, int height) =>
		new Cairo.ImageSurface(Cairo.Format.Argb32, Math.Max(1, width), Math.Max(1, height));

	void Changed()
	{
		CompositionChanges.Stamp++;
		PixelsChanged?.Invoke();
		Invalidate();
	}

	public void Resize(SizeInt32 sizePixels)
	{
		CheckSize(sizePixels.Width, sizePixels.Height, nameof(sizePixels));
		var resized = Create(sizePixels.Width, sizePixels.Height);
		using (var ctx = new Cairo.Context(resized))
		{
			ctx.SetSourceSurface(_image, 0, 0);
			ctx.Paint();
		}
		resized.Flush();
		_image.Dispose();
		_image = resized;
		Changed();
	}

	public void Scroll(PointInt32 offset) => ScrollCore(offset, Whole(), Whole());

	public void Scroll(PointInt32 offset, RectInt32 scrollRect) => ScrollCore(offset, scrollRect, Whole());

	public void ScrollWithClip(PointInt32 offset, RectInt32 clipRect) => ScrollCore(offset, Whole(), clipRect);

	public void ScrollWithClip(PointInt32 offset, RectInt32 clipRect, RectInt32 scrollRect) =>
		ScrollCore(offset, scrollRect, clipRect);

	RectInt32 Whole() => new RectInt32(0, 0, _image.Width, _image.Height);

	/// <summary>Moves the pixels of the scroll rectangle by the offset; only the clipped part of the result is written.</summary>
	void ScrollCore(PointInt32 offset, RectInt32 scrollRect, RectInt32 clipRect)
	{
		var moved = Intersect(Intersect(Whole(), scrollRect), clipRect, offset);
		if (moved.Width <= 0 || moved.Height <= 0)
			return;
		using var copy = Create(_image.Width, _image.Height);
		using (var ctx = new Cairo.Context(copy))
		{
			ctx.SetSourceSurface(_image, 0, 0);
			ctx.Paint();
		}
		copy.Flush();
		using (var ctx = new Cairo.Context(_image))
		{
			ctx.Operator = Cairo.Operator.Source;
			ctx.Rectangle(moved.X, moved.Y, moved.Width, moved.Height);
			ctx.Clip();
			ctx.SetSourceSurface(copy, offset.X, offset.Y);
			ctx.Paint();
		}
		_image.Flush();
		_image.MarkDirty();
		Changed();
	}

	static RectInt32 Intersect(RectInt32 a, RectInt32 b)
	{
		int x = Math.Max(a.X, b.X), y = Math.Max(a.Y, b.Y);
		int right = Math.Min(a.X + a.Width, b.X + b.Width), bottom = Math.Min(a.Y + a.Height, b.Y + b.Height);
		return new RectInt32(x, y, Math.Max(0, right - x), Math.Max(0, bottom - y));
	}

	/// <summary>The destination of a scroll: the source rectangle moved by the offset, clipped.</summary>
	static RectInt32 Intersect(RectInt32 source, RectInt32 clip, PointInt32 offset) =>
		Intersect(new RectInt32(source.X + offset.X, source.Y + offset.Y, source.Width, source.Height), clip);

	// ---- the drawing the layer itself does -------------------------------------------------------------------

	/// <summary>Runs <paramref name="draw"/> on a context of the surface, clipped to the rectangle (the whole by default).</summary>
	internal void Draw(Action<Cairo.Context> draw, RectInt32? update = null)
	{
		using (var ctx = new Cairo.Context(_image))
		{
			var rect = update ?? Whole();
			ctx.Rectangle(rect.X, rect.Y, rect.Width, rect.Height);
			ctx.Clip();
			draw(ctx);
		}
		_image.Flush();
		_image.MarkDirty();
		Changed();
	}

	/// <summary>The pixel at (x, y) as premultiplied alpha, red, green, blue.</summary>
	internal (byte A, byte R, byte G, byte B) PixelAt(int x, int y)
	{
		_image.Flush();
		var data = new byte[4];
		global::System.Runtime.InteropServices.Marshal.Copy(_image.DataPtr + y * _image.Stride + x * 4, data, 0, 4);
		return (data[3], data[2], data[1], data[0]);
	}

	/// <summary>The image itself, lent for one paint (see <c>PixelLease</c>): no copy is made.</summary>
	internal Cairo.ImageSurface? AcquireImage()
	{
		_image.Flush();
		return _image;
	}

	/// <summary>Discards the content outside the rectangles (a virtual surface gives that memory back).</summary>
	internal void ClearOutside(RectInt32[] keep)
	{
		using (var ctx = new Cairo.Context(_image))
		{
			ctx.Operator = Cairo.Operator.Clear;
			ctx.Rectangle(0, 0, _image.Width, _image.Height);
			foreach (var rect in keep)
				ctx.Rectangle(rect.X, rect.Y, rect.Width, rect.Height);
			ctx.FillRule = Cairo.FillRule.EvenOdd;
			ctx.Fill();
		}
		_image.Flush();
		_image.MarkDirty();
		Changed();
	}

}

/// <summary>
/// A drawing surface of a size the GPU could not hold at once. Fallback: Windows backs it with sparse tiles; here one
/// image backs it, so it has the size cap of <see cref="CompositionDrawingSurface"/> (8192 on a side, 16 million pixels;
/// a bigger size throws <see cref="ArgumentOutOfRangeException"/>).
/// <see cref="Trim"/> tells which regions stay in use:
/// the layer discards the content outside them, so the application has to draw it again before it is shown (the real
/// surface frees the memory of the unused tiles).
/// </summary>
public class CompositionVirtualDrawingSurface : CompositionDrawingSurface
{
	internal CompositionVirtualDrawingSurface(Compositor compositor, SizeInt32 size, DirectXPixelFormat pixelFormat,
		DirectXAlphaMode alphaMode) : base(compositor, size, pixelFormat, alphaMode)
	{
	}

	public void Trim(RectInt32[] rects)
	{
		if (rects == null)
			throw new ArgumentNullException(nameof(rects));
		ClearOutside(rects);
	}
}

/// <summary>
/// A surface with a chain of levels, each half the size of the one before (down to one pixel), as
/// <see cref="GetDrawingSurfaceForLevel"/> gives them. Fallback: a brush draws level 0; the layer has no mip
/// selection by scale, because Cairo samples the one image bilinearly.
/// </summary>
public sealed class CompositionMipmapSurface : CompositionObject, ICompositionSurface
{
	readonly List<CompositionDrawingSurface> _levels = new List<CompositionDrawingSurface>();

	internal CompositionMipmapSurface(Compositor compositor, SizeInt32 size, DirectXPixelFormat pixelFormat,
		DirectXAlphaMode alphaMode) : base(compositor)
	{
		if (size.Width <= 0 || size.Height <= 0)
			throw new ArgumentOutOfRangeException(nameof(size));
		PixelFormat = pixelFormat;
		AlphaMode = alphaMode;
		SizeInt32 = size;
		int width = size.Width, height = size.Height;
		while (true)
		{
			var level = new CompositionDrawingSurface(compositor, new SizeInt32(width, height), pixelFormat, alphaMode);
			level.AddRenderParent(this);
			level.PixelsChanged += () => PixelsChanged?.Invoke();
			_levels.Add(level);
			if (width == 1 && height == 1)
				break;
			width = Math.Max(1, width / 2);
			height = Math.Max(1, height / 2);
		}
	}

	public DirectXAlphaMode AlphaMode { get; }

	public uint LevelCount => (uint)_levels.Count;

	public DirectXPixelFormat PixelFormat { get; }

	public SizeInt32 SizeInt32 { get; }

	public CompositionDrawingSurface GetDrawingSurfaceForLevel(uint level)
	{
		if (level >= _levels.Count)
			throw new ArgumentOutOfRangeException(nameof(level));
		return _levels[(int)level];
	}

	internal event Action? PixelsChanged;


	internal Cairo.ImageSurface? AcquireImage() => _levels[0].AcquireImage();
}

/// <summary>Raised when the rendering device of a graphics device is replaced; its surfaces must be drawn again.</summary>
public sealed class RenderingDeviceReplacedEventArgs : CompositionObject
{
	internal RenderingDeviceReplacedEventArgs(Compositor compositor, CompositionGraphicsDevice device) : base(compositor)
	{
		GraphicsDevice = device;
	}

	public CompositionGraphicsDevice GraphicsDevice { get; }
}

/// <summary>
/// Makes the drawing surfaces. Windows gets one from an interop call (<c>ICompositorInterop</c>, Win2D's
/// <c>CanvasComposition.CreateCompositionGraphicsDevice</c>), which GTK does not have: the device has no public
/// constructor and the layer makes it internally. There is no GPU device to lose, so
/// <see cref="RenderingDeviceReplaced"/> is never raised, and <see cref="Trim"/> has no GPU memory to give back.
/// </summary>
public sealed class CompositionGraphicsDevice : CompositionObject
{
	internal CompositionGraphicsDevice(Compositor compositor) : base(compositor)
	{
	}

	public event TypedEventHandler<CompositionGraphicsDevice, RenderingDeviceReplacedEventArgs>? RenderingDeviceReplaced;

	internal void RaiseRenderingDeviceReplaced() =>
		RenderingDeviceReplaced?.Invoke(this, new RenderingDeviceReplacedEventArgs(Compositor, this));

	public CompositionDrawingSurface CreateDrawingSurface(Size sizePixels, DirectXPixelFormat pixelFormat,
		DirectXAlphaMode alphaMode) =>
		CreateDrawingSurface2(new SizeInt32((int)Math.Ceiling(sizePixels.Width), (int)Math.Ceiling(sizePixels.Height)),
			pixelFormat, alphaMode);

	public CompositionDrawingSurface CreateDrawingSurface2(SizeInt32 sizePixels, DirectXPixelFormat pixelFormat,
		DirectXAlphaMode alphaMode) => new CompositionDrawingSurface(Compositor, sizePixels, pixelFormat, alphaMode);

	public CompositionVirtualDrawingSurface CreateVirtualDrawingSurface(SizeInt32 sizePixels,
		DirectXPixelFormat pixelFormat, DirectXAlphaMode alphaMode) =>
		new CompositionVirtualDrawingSurface(Compositor, sizePixels, pixelFormat, alphaMode);

	public CompositionMipmapSurface CreateMipmapSurface(SizeInt32 sizePixels, DirectXPixelFormat pixelFormat,
		DirectXAlphaMode alphaMode) => new CompositionMipmapSurface(Compositor, sizePixels, pixelFormat, alphaMode);

	public void Trim()
	{
	}

	/// <summary>
	/// Draws the visual tree into a new surface of the given size, from the top left corner of the visual (its own
	/// offset is left out) without scaling; what lies outside the size is cut off. <paramref name="sdrBoost"/> is not
	/// used (there is no HDR).
	/// </summary>
	public IAsyncOperation<ICompositionSurface> CaptureAsync(Visual captureVisual, SizeInt32 size,
		DirectXPixelFormat pixelFormat, DirectXAlphaMode alphaMode, float sdrBoost)
	{
		if (captureVisual == null)
			throw new ArgumentNullException(nameof(captureVisual));
		var surface = new CompositionDrawingSurface(Compositor, size, pixelFormat, alphaMode);
		surface.Draw(ctx =>
		{
			var anchor = captureVisual.AnchorPoint;
			ctx.Translate(-(captureVisual.Offset.X - anchor.X * captureVisual.Size.X),
				-(captureVisual.Offset.Y - anchor.Y * captureVisual.Size.Y));
			CompositionRenderer.Paint(captureVisual, ctx, captureVisual.Size.X, captureVisual.Size.Y);
		});
		return Async.FromTask(Task.FromResult<ICompositionSurface>(surface));
	}
}

public sealed partial class Compositor
{
	/// <summary>The layer's own device (see <see cref="CompositionGraphicsDevice"/>); not part of the public surface.</summary>
	internal CompositionGraphicsDevice CreateGraphicsDevice() => new CompositionGraphicsDevice(this);
}
