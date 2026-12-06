using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Xml.Linq;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Draws an SVG document to pixels with what the GTK runtime has: GtkSvg (GTK 4.20 and later, drawn through the
/// software node renderer, so no display is needed), else the gdk-pixbuf SVG loader (librsvg). When neither exists
/// <see cref="IsAvailable"/> is false and the source fails to open.
/// </summary>
static class SvgRasterizer
{
	delegate IntPtr BytesNewFn(IntPtr data, nuint size);

	delegate IntPtr PtrFn(IntPtr a);

	delegate IntPtr NoArgFn();

	delegate void PaintableSnapshotFn(IntPtr paintable, IntPtr snapshot, double width, double height);

	delegate void DrawFn(IntPtr node, IntPtr cairo);

	delegate void UnrefFn(IntPtr obj);

	delegate int IntFn(IntPtr a);

	delegate IntPtr LoaderNewFn(string mime, out IntPtr error);

	delegate void SetSizeFn(IntPtr loader, int width, int height);

	delegate int LoaderWriteFn(IntPtr loader, IntPtr data, nuint count, out IntPtr error);

	delegate int LoaderCloseFn(IntPtr loader, out IntPtr error);

	static T Fn<T>(IntPtr lib, string symbol) where T : Delegate =>
		Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib, symbol));

	static string Lib(string windows, string linux, string mac) =>
		RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? windows
		: RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? mac : linux;

	static IntPtr Gtk() => NativeLibrary.Load(Lib("gtk-4-1.dll", "libgtk-4.so.1", "libgtk-4.1.dylib"));

	static IntPtr GObject() => NativeLibrary.Load(Lib("gobject-2.0-0.dll", "libgobject-2.0.so.0", "libgobject-2.0.0.dylib"));

	static IntPtr GLib() => NativeLibrary.Load(Lib("glib-2.0-0.dll", "libglib-2.0.so.0", "libglib-2.0.0.dylib"));

	static IntPtr Pixbuf() =>
		NativeLibrary.Load(Lib("gdk_pixbuf-2.0-0.dll", "libgdk_pixbuf-2.0.so.0", "libgdk_pixbuf-2.0.0.dylib"));

	static bool HasGtkSvg()
	{
		try { return NativeLibrary.TryGetExport(Gtk(), "gtk_svg_new_from_bytes", out _); }
		catch (Exception e) when (e is DllNotFoundException or BadImageFormatException) { return false; }
	}

	static bool HasPixbufSvg()
	{
		try
		{
			var lib = Pixbuf();
			var loader = Fn<LoaderNewFn>(lib, "gdk_pixbuf_loader_new_with_mime_type")("image/svg+xml", out var error);
			if (loader == IntPtr.Zero)
				return false;
			Fn<UnrefFn>(GObject(), "g_object_unref")(loader);
			return true;
		}
		catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
		{
			return false;
		}
	}

	static bool? _available;

	/// <summary>Whether this machine can rasterize SVG at all.</summary>
	public static bool IsAvailable => _available ??= HasGtkSvg() || HasPixbufSvg();

	/// <summary>The size of the document in pixels (width and height, else the view box), or null for an empty one.</summary>
	public static (double Width, double Height)? IntrinsicSize(XElement root)
	{
		double? width = Length(root.Attribute("width")?.Value), height = Length(root.Attribute("height")?.Value);
		var box = root.Attribute("viewBox")?.Value?.Split(new[] { ' ', ',', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
		if (box is { Length: 4 }
			&& double.TryParse(box[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double bw)
			&& double.TryParse(box[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double bh) && bw > 0 && bh > 0)
		{
			if (width == null && height == null) return (bw, bh);
			if (width == null) return (height!.Value * bw / bh, height.Value);
			if (height == null) return (width.Value, width.Value * bh / bw);
		}
		return width is > 0 && height is > 0 ? (width.Value, height.Value) : null;
	}

	static double? Length(string? text)
	{
		if (string.IsNullOrWhiteSpace(text) || text!.EndsWith("%", StringComparison.Ordinal))
			return null;
		text = text.Trim();
		double scale = 1;
		foreach (var (unit, factor) in new[] { ("px", 1.0), ("pt", 96.0 / 72), ("pc", 16.0), ("in", 96.0), ("mm", 96 / 25.4),
			("cm", 96 / 2.54), ("em", 16.0) })
		{
			if (text.EndsWith(unit, StringComparison.Ordinal))
			{
				text = text[..^unit.Length];
				scale = factor;
				break;
			}
		}
		return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v * scale : null;
	}

	/// <summary>The document as premultiplied BGRA pixels at the given size, or null when it could not be drawn.</summary>
	public static byte[]? Render(byte[] svg, int width, int height)
	{
		try
		{
			if (HasGtkSvg())
				return RenderWithGtk(svg, width, height) ?? RenderWithPixbuf(svg, width, height);
			return RenderWithPixbuf(svg, width, height);
		}
		catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
		{
			return null;
		}
	}

	static byte[]? RenderWithGtk(byte[] svg, int width, int height)
	{
		var gtk = Gtk();
		var unref = Fn<UnrefFn>(GObject(), "g_object_unref");
		var handle = GCHandle.Alloc(svg, GCHandleType.Pinned);
		IntPtr gbytes, paintable = IntPtr.Zero, snapshot, node = IntPtr.Zero;
		try { gbytes = Fn<BytesNewFn>(GLib(), "g_bytes_new")(handle.AddrOfPinnedObject(), (nuint)svg.Length); }
		finally { handle.Free(); }
		try
		{
			paintable = Fn<PtrFn>(gtk, "gtk_svg_new_from_bytes")(gbytes);
			if (paintable == IntPtr.Zero)
				return null;
			snapshot = Fn<NoArgFn>(gtk, "gtk_snapshot_new")();
			Fn<PaintableSnapshotFn>(gtk, "gdk_paintable_snapshot")(paintable, snapshot, width, height);
			node = Fn<PtrFn>(gtk, "gtk_snapshot_free_to_node")(snapshot);
			if (node == IntPtr.Zero)
				return null;
			using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, width, height);
			using (var cr = new Cairo.Context(surface))
				Fn<DrawFn>(gtk, "gsk_render_node_draw")(node, cr.Handle);
			surface.Flush();
			var data = new byte[width * height * 4];
			Array.Copy(surface.Data, data, Math.Min(data.Length, surface.Data.Length));
			return data;
		}
		finally
		{
			if (node != IntPtr.Zero) Fn<UnrefFn>(gtk, "gsk_render_node_unref")(node);
			if (paintable != IntPtr.Zero) unref(paintable);
			Fn<UnrefFn>(GLib(), "g_bytes_unref")(gbytes);
		}
	}

	static byte[]? RenderWithPixbuf(byte[] svg, int width, int height)
	{
		var lib = Pixbuf();
		var loader = Fn<LoaderNewFn>(lib, "gdk_pixbuf_loader_new_with_mime_type")("image/svg+xml", out _);
		if (loader == IntPtr.Zero)
			return null;
		var unref = Fn<UnrefFn>(GObject(), "g_object_unref");
		var handle = GCHandle.Alloc(svg, GCHandleType.Pinned);
		try
		{
			Fn<SetSizeFn>(lib, "gdk_pixbuf_loader_set_size")(loader, width, height);
			if (Fn<LoaderWriteFn>(lib, "gdk_pixbuf_loader_write")(loader, handle.AddrOfPinnedObject(), (nuint)svg.Length, out _) == 0
				| Fn<LoaderCloseFn>(lib, "gdk_pixbuf_loader_close")(loader, out _) == 0)
				return null;
			var pixbuf = Fn<PtrFn>(lib, "gdk_pixbuf_loader_get_pixbuf")(loader);
			if (pixbuf == IntPtr.Zero)
				return null;
			int w = Fn<IntFn>(lib, "gdk_pixbuf_get_width")(pixbuf), h = Fn<IntFn>(lib, "gdk_pixbuf_get_height")(pixbuf);
			int stride = Fn<IntFn>(lib, "gdk_pixbuf_get_rowstride")(pixbuf), channels = Fn<IntFn>(lib, "gdk_pixbuf_get_n_channels")(pixbuf);
			var pixels = Fn<PtrFn>(lib, "gdk_pixbuf_get_pixels")(pixbuf);
			var data = new byte[width * height * 4];
			var row = new byte[stride];
			for (int y = 0; y < Math.Min(h, height); y++)
			{
				Marshal.Copy(pixels + y * stride, row, 0, Math.Min(stride, w * channels));
				for (int x = 0; x < Math.Min(w, width); x++)
				{
					byte a = channels == 4 ? row[x * 4 + 3] : (byte)255;
					int o = (y * width + x) * 4;
					data[o] = (byte)(row[x * channels + 2] * a / 255);
					data[o + 1] = (byte)(row[x * channels + 1] * a / 255);
					data[o + 2] = (byte)(row[x * channels] * a / 255);
					data[o + 3] = a;
				}
			}
			return data;
		}
		finally
		{
			handle.Free();
			unref(loader);
		}
	}
}
