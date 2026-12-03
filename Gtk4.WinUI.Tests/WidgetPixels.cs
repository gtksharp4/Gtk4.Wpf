using System;
using System.Runtime.InteropServices;

namespace Gtk4.WinUI.Tests;

/// <summary>The pixels of a mapped widget as GTK renders them (premultiplied BGRA), read back from a GDK texture.</summary>
sealed class WidgetPixels
{
	delegate IntPtr PtrFn(IntPtr a);

	delegate IntPtr NoArgFn();

	delegate void PaintableSnapshotFn(IntPtr paintable, IntPtr snapshot, double width, double height);

	delegate IntPtr RenderFn(IntPtr renderer, IntPtr node, IntPtr viewport);

	delegate int IntFn(IntPtr a);

	delegate void DownloadFn(IntPtr texture, IntPtr data, nuint stride);

	delegate void UnrefFn(IntPtr obj);

	readonly byte[] _data;
	readonly int _stride;

	WidgetPixels(byte[] data, int width, int height)
	{
		_data = data;
		Width = width;
		Height = height;
		_stride = width * 4;
	}

	public int Width { get; }

	public int Height { get; }

	static T Fn<T>(IntPtr lib, string symbol) where T : Delegate =>
		Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib, symbol));

	static IntPtr Load(string windows, string linux, string mac) => NativeLibrary.Load(
		RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? windows
		: RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? mac : linux);

	public static WidgetPixels Capture(Gtk.Widget widget)
	{
		int width = widget.Width, height = widget.Height;
		var gtk = Load("gtk-4-1.dll", "libgtk-4.so.1", "libgtk-4.1.dylib");
		var gobject = Load("gobject-2.0-0.dll", "libgobject-2.0.so.0", "libgobject-2.0.0.dylib");
		var unref = Fn<UnrefFn>(gobject, "g_object_unref");
		IntPtr paintable = Fn<PtrFn>(gtk, "gtk_widget_paintable_new")(widget.Handle);
		IntPtr snapshot = Fn<NoArgFn>(gtk, "gtk_snapshot_new")();
		Fn<PaintableSnapshotFn>(gtk, "gdk_paintable_snapshot")(paintable, snapshot, width, height);
		IntPtr node = Fn<PtrFn>(gtk, "gtk_snapshot_free_to_node")(snapshot);
		IntPtr texture = IntPtr.Zero;
		try
		{
			IntPtr native = Fn<PtrFn>(gtk, "gtk_widget_get_native")(widget.Handle);
			IntPtr renderer = Fn<PtrFn>(gtk, "gtk_native_get_renderer")(native);
			texture = Fn<RenderFn>(gtk, "gsk_renderer_render_texture")(renderer, node, IntPtr.Zero);
			int w = Fn<IntFn>(gtk, "gdk_texture_get_width")(texture), h = Fn<IntFn>(gtk, "gdk_texture_get_height")(texture);
			var data = new byte[w * h * 4];
			var pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
			try { Fn<DownloadFn>(gtk, "gdk_texture_download")(texture, pinned.AddrOfPinnedObject(), (nuint)(w * 4)); }
			finally { pinned.Free(); }
			return new WidgetPixels(data, w, h);
		}
		finally
		{
			if (texture != IntPtr.Zero) unref(texture);
			unref(paintable);
			if (node != IntPtr.Zero) Fn<UnrefFn>(gtk, "gsk_render_node_unref")(node);
		}
	}

	/// <summary>The colour at (<paramref name="x"/>, <paramref name="y"/>), alpha un-premultiplied.</summary>
	public (byte A, byte R, byte G, byte B) At(int x, int y)
	{
		int i = y * _stride + x * 4;
		byte a = _data[i + 3];
		byte Un(byte c) => a == 0 ? (byte)0 : (byte)Math.Min(255, c * 255 / a);
		return (a, Un(_data[i + 2]), Un(_data[i + 1]), Un(_data[i]));
	}
}
