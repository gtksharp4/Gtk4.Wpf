using System;
using System.Runtime.InteropServices;

namespace Microsoft.UI.Xaml;

/// <summary>Renders a mapped widget to a PNG with GTK's own snapshot path; GtkSharp4 binds none of it.</summary>
static class GtkSnapshotWriter
{
	delegate IntPtr PtrFn(IntPtr a);

	delegate IntPtr NoArgFn();

	delegate void PaintableSnapshotFn(IntPtr paintable, IntPtr snapshot, double width, double height);

	delegate IntPtr RenderFn(IntPtr renderer, IntPtr node, IntPtr viewport);

	delegate int SaveFn(IntPtr texture, IntPtr filename);

	delegate void UnrefFn(IntPtr obj);

	static T Fn<T>(IntPtr lib, string symbol) where T : Delegate =>
		NativeLibrary.TryGetExport(lib, symbol, out var address)
			? Marshal.GetDelegateForFunctionPointer<T>(address)
			: throw new EntryPointNotFoundException("GTK does not export " + symbol + ".");

	static IntPtr Load(string windows, string linux, string mac)
	{
		string name = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? windows
			: RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? mac : linux;
		return NativeLibrary.TryLoad(name, out var handle)
			? handle
			: throw new DllNotFoundException("The native library " + name + " could not be loaded.");
	}

	public static void Save(Gtk.Widget widget, string path)
	{
		int width = widget.Width, height = widget.Height;
		if (!widget.IsMapped || width <= 0 || height <= 0)
			throw new InvalidOperationException("The widget is not mapped or has no size.");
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
			if (node == IntPtr.Zero)
				throw new InvalidOperationException("The widget produced nothing to render.");
			IntPtr native = Fn<PtrFn>(gtk, "gtk_widget_get_native")(widget.Handle);
			IntPtr renderer = Fn<PtrFn>(gtk, "gtk_native_get_renderer")(native);
			texture = Fn<RenderFn>(gtk, "gsk_renderer_render_texture")(renderer, node, IntPtr.Zero);
			IntPtr name = Marshal.StringToCoTaskMemUTF8(path);
			try
			{
				if (texture == IntPtr.Zero || Fn<SaveFn>(gtk, "gdk_texture_save_to_png")(texture, name) == 0)
					throw new InvalidOperationException("GTK could not render the widget to a PNG.");
			}
			finally { Marshal.FreeCoTaskMem(name); }
		}
		finally
		{
			if (texture != IntPtr.Zero) unref(texture);
			if (paintable != IntPtr.Zero) unref(paintable);
			if (node != IntPtr.Zero) Fn<UnrefFn>(gtk, "gsk_render_node_unref")(node);
		}
	}
}
