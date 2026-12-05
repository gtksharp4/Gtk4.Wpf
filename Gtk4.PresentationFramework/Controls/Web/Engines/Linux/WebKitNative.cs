using System;
using System.Runtime.InteropServices;

namespace System.Windows.Controls.Web.Engines;

/// <summary>The WebKitGTK 6.0, JavaScriptCore and GLib entry points of the Linux engine (never called elsewhere).</summary>
static class WebKitNative
{
	public const string WebKitLib = "libwebkitgtk-6.0.so.4";
	public const string JscLib = "libjavascriptcoregtk-6.0.so.1";
	const string GObject = "libgobject-2.0.so.0";
	const string GLib = "libglib-2.0.so.0";
	const string Gio = "libgio-2.0.so.0";

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	public delegate void AsyncReadyCallback(IntPtr source, IntPtr result, IntPtr userData);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	public delegate void SchemeCallback(IntPtr request, IntPtr userData);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	public delegate int IdleCallback(IntPtr userData);

	[StructLayout(LayoutKind.Sequential)]
	public struct GdkRgba
	{
		public float Red;
		public float Green;
		public float Blue;
		public float Alpha;
	}

	// WebKitLoadEvent
	public const int LoadStarted = 0;
	public const int LoadRedirected = 1;
	public const int LoadCommitted = 2;
	public const int LoadFinished = 3;

	// WebKitPolicyDecisionType
	public const int PolicyNavigationAction = 0;

	// GObject / GLib

	[DllImport(GObject, CallingConvention = CallingConvention.Cdecl)]
	public static extern ulong g_signal_connect_data(IntPtr instance, [MarshalAs(UnmanagedType.LPUTF8Str)] string signal,
		IntPtr handler, IntPtr data, IntPtr destroyData, int flags);

	[DllImport(GObject, CallingConvention = CallingConvention.Cdecl)]
	public static extern void g_signal_handler_disconnect(IntPtr instance, ulong id);

	[DllImport(GObject, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr g_object_ref(IntPtr obj);

	[DllImport(GObject, CallingConvention = CallingConvention.Cdecl)]
	public static extern void g_object_unref(IntPtr obj);

	// g_object_new is variadic. A fixed-argument call is safe on the supported Linux ABIs (x86-64 SysV and arm64: the
	// arguments are pointers and AL only sizes the XMM save area).
	[DllImport(GObject, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr g_object_new(IntPtr type, [MarshalAs(UnmanagedType.LPUTF8Str)] string property,
		IntPtr value, IntPtr terminator);

	[DllImport(GLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void g_free(IntPtr memory);

	[DllImport(GLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr g_malloc(UIntPtr size);

	[DllImport(GLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void g_error_free(IntPtr error);

	[DllImport(GLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr g_quark_to_string(uint quark);

	[DllImport(GLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint g_idle_add(IdleCallback callback, IntPtr userData);

	[DllImport(Gio, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr g_memory_input_stream_new_from_data(IntPtr data, IntPtr length, IntPtr destroy);

	// JavaScriptCore

	[DllImport(JscLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern int jsc_value_is_undefined(IntPtr value);

	[DllImport(JscLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern int jsc_value_is_null(IntPtr value);

	[DllImport(JscLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr jsc_value_to_json(IntPtr value, uint indent);

	[DllImport(JscLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr jsc_value_to_string(IntPtr value);

	// WebKit

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint webkit_get_major_version();

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint webkit_get_minor_version();

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint webkit_get_micro_version();

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_view_new();

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_view_get_type();

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_network_session_new(
		[MarshalAs(UnmanagedType.LPUTF8Str)] string dataDirectory,
		[MarshalAs(UnmanagedType.LPUTF8Str)] string cacheDirectory);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_network_session_new_ephemeral();

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_web_view_load_uri(IntPtr view, [MarshalAs(UnmanagedType.LPUTF8Str)] string uri);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_web_view_load_html(IntPtr view, [MarshalAs(UnmanagedType.LPUTF8Str)] string content,
		IntPtr baseUri);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_web_view_reload(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_web_view_stop_loading(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_web_view_go_back(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_web_view_go_forward(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern int webkit_web_view_can_go_back(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern int webkit_web_view_can_go_forward(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_view_get_uri(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_view_get_title(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_view_get_settings(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_view_get_context(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_view_get_user_content_manager(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_view_get_back_forward_list(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_view_get_main_resource(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_web_view_set_background_color(IntPtr view, ref GdkRgba color);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_web_view_evaluate_javascript(IntPtr view,
		[MarshalAs(UnmanagedType.LPUTF8Str)] string script, IntPtr length, IntPtr worldName, IntPtr sourceUri,
		IntPtr cancellable, IntPtr callback, IntPtr userData);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_view_evaluate_javascript_finish(IntPtr view, IntPtr result, out IntPtr error);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_web_resource_get_response(IntPtr resource);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern uint webkit_uri_response_get_status_code(IntPtr response);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_settings_set_enable_javascript(IntPtr settings, int enabled);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_settings_set_enable_javascript_markup(IntPtr settings, int enabled);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_web_view_terminate_web_process(IntPtr view);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_uri_scheme_request_get_web_view(IntPtr request);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_settings_set_enable_developer_extras(IntPtr settings, int enabled);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_settings_set_user_agent(IntPtr settings, IntPtr userAgent);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern int webkit_user_content_manager_register_script_message_handler(IntPtr manager,
		[MarshalAs(UnmanagedType.LPUTF8Str)] string name, IntPtr worldName);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_user_content_manager_unregister_script_message_handler(IntPtr manager,
		[MarshalAs(UnmanagedType.LPUTF8Str)] string name, IntPtr worldName);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_user_script_new([MarshalAs(UnmanagedType.LPUTF8Str)] string source,
		int injectedFrames, int injectionTime, IntPtr allowList, IntPtr blockList);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_user_script_unref(IntPtr script);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_user_content_manager_add_script(IntPtr manager, IntPtr script);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_user_content_manager_remove_script(IntPtr manager, IntPtr script);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_navigation_policy_decision_get_navigation_action(IntPtr decision);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_navigation_action_get_request(IntPtr action);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_uri_request_get_uri(IntPtr request);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern int webkit_navigation_action_is_user_gesture(IntPtr action);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern int webkit_navigation_action_is_redirect(IntPtr action);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_policy_decision_use(IntPtr decision);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_policy_decision_ignore(IntPtr decision);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_web_context_register_uri_scheme(IntPtr context,
		[MarshalAs(UnmanagedType.LPUTF8Str)] string scheme, IntPtr callback, IntPtr userData, IntPtr destroyNotify);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_uri_scheme_request_get_uri(IntPtr request);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern IntPtr webkit_uri_scheme_response_new(IntPtr stream, IntPtr length);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_uri_scheme_response_set_status(IntPtr response, uint status,
		[MarshalAs(UnmanagedType.LPUTF8Str)] string reason);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_uri_scheme_response_set_content_type(IntPtr response,
		[MarshalAs(UnmanagedType.LPUTF8Str)] string contentType);

	[DllImport(WebKitLib, CallingConvention = CallingConvention.Cdecl)]
	public static extern void webkit_uri_scheme_request_finish_with_response(IntPtr request, IntPtr response);

	/// <summary>Reads a UTF-8 string the caller does not own.</summary>
	public static string? Utf8(IntPtr text) => text == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(text);

	/// <summary>Reads and frees a UTF-8 string the caller owns.</summary>
	public static string? TakeUtf8(IntPtr text)
	{
		if (text == IntPtr.Zero)
			return null;
		try
		{
			return Marshal.PtrToStringUTF8(text);
		}
		finally
		{
			g_free(text);
		}
	}

	/// <summary>Loads an entry point that older WebKitGTK builds lack; <c>Zero</c> when absent.</summary>
	public static IntPtr Optional(string name)
	{
		if (!NativeLibrary.TryLoad(WebKitLib, out var lib))
			return IntPtr.Zero;
		return NativeLibrary.TryGetExport(lib, name, out var address) ? address : IntPtr.Zero;
	}
}
