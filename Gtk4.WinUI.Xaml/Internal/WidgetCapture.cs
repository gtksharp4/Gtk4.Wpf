using System;
using System.Runtime.InteropServices;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Renders a mapped GTK widget to pixels the way GTK draws it (the widget's own snapshot, drawn by the renderer of its
/// window and read back from a GDK texture). The functions are called by name because the binding does not export
/// them all.
/// </summary>
static class WidgetCapture
{
	delegate IntPtr PtrFn(IntPtr a);

	delegate IntPtr NoArgFn();

	delegate void PaintableSnapshotFn(IntPtr paintable, IntPtr snapshot, double width, double height);

	delegate void ScaleFn(IntPtr snapshot, float x, float y);

	delegate IntPtr RenderFn(IntPtr renderer, IntPtr node, IntPtr viewport);

	delegate int IntFn(IntPtr a);

	delegate void DownloadFn(IntPtr texture, IntPtr data, nuint stride);

	delegate void UnrefFn(IntPtr obj);

	static T Fn<T>(IntPtr lib, string symbol) where T : Delegate =>
		Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib, symbol));

	static IntPtr Load(string windows, string linux, string mac) => NativeLibrary.Load(
		RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? windows
		: RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? mac : linux);

	/// <summary>
	/// The widget as premultiplied BGRA pixels, <paramref name="pixelWidth"/> by <paramref name="pixelHeight"/>
	/// (the widget scaled to that size), or null when it has no renderer (it is not in a realized window).
	/// </summary>
	public static byte[]? Capture(Gtk.Widget widget, int pixelWidth, int pixelHeight)
	{
		int width = widget.Width, height = widget.Height;
		if (width <= 0 || height <= 0 || pixelWidth <= 0 || pixelHeight <= 0)
			return null;
		var gtk = Load("gtk-4-1.dll", "libgtk-4.so.1", "libgtk-4.1.dylib");
		var gobject = Load("gobject-2.0-0.dll", "libgobject-2.0.so.0", "libgobject-2.0.0.dylib");
		var unref = Fn<UnrefFn>(gobject, "g_object_unref");
		IntPtr native = Fn<PtrFn>(gtk, "gtk_widget_get_native")(widget.Handle);
		IntPtr renderer = native == IntPtr.Zero ? IntPtr.Zero : Fn<PtrFn>(gtk, "gtk_native_get_renderer")(native);
		if (renderer == IntPtr.Zero)
			return null;
		IntPtr paintable = Fn<PtrFn>(gtk, "gtk_widget_paintable_new")(widget.Handle);
		IntPtr snapshot = Fn<NoArgFn>(gtk, "gtk_snapshot_new")();
		if (pixelWidth != width || pixelHeight != height)
			Fn<ScaleFn>(gtk, "gtk_snapshot_scale")(snapshot, (float)pixelWidth / width, (float)pixelHeight / height);
		Fn<PaintableSnapshotFn>(gtk, "gdk_paintable_snapshot")(paintable, snapshot, width, height);
		IntPtr node = Fn<PtrFn>(gtk, "gtk_snapshot_free_to_node")(snapshot);
		IntPtr texture = IntPtr.Zero;
		var viewport = GCHandle.Alloc(new float[] { 0, 0, pixelWidth, pixelHeight }, GCHandleType.Pinned);
		try
		{
			texture = Fn<RenderFn>(gtk, "gsk_renderer_render_texture")(renderer, node, viewport.AddrOfPinnedObject());
			if (texture == IntPtr.Zero)
				return null;
			int w = Fn<IntFn>(gtk, "gdk_texture_get_width")(texture), h = Fn<IntFn>(gtk, "gdk_texture_get_height")(texture);
			var data = new byte[w * h * 4];
			var pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
			try { Fn<DownloadFn>(gtk, "gdk_texture_download")(texture, pinned.AddrOfPinnedObject(), (nuint)(w * 4)); }
			finally { pinned.Free(); }
			return w == pixelWidth && h == pixelHeight ? data : Crop(data, w, h, pixelWidth, pixelHeight);
		}
		finally
		{
			viewport.Free();
			if (texture != IntPtr.Zero) unref(texture);
			unref(paintable);
			if (node != IntPtr.Zero) Fn<UnrefFn>(gtk, "gsk_render_node_unref")(node);
		}
	}

	static byte[] Crop(byte[] data, int w, int h, int targetWidth, int targetHeight)
	{
		var result = new byte[targetWidth * targetHeight * 4];
		int rows = Math.Min(h, targetHeight), bytes = Math.Min(w, targetWidth) * 4;
		for (int y = 0; y < rows; y++)
			Buffer.BlockCopy(data, y * w * 4, result, y * targetWidth * 4, bytes);
		return result;
	}
}
