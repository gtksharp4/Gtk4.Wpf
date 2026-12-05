using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using static System.Windows.Controls.Web.Engines.WebKitNative;

namespace System.Windows.Controls.Web.Engines;

// Virtual host mapping. WebKitGTK cannot intercept https for an arbitrary host, so a mapped host is served from the
// custom scheme "gtk4-vhost://host/path": navigations to http(s)://host/... are redirected to it, and Source and the
// navigation events report the https form again.
sealed partial class WebKitGtkEngine
{
	const string Scheme = "gtk4-vhost";
	const string SchemePrefix = Scheme + "://";

	static readonly SchemeCallback SchemeThunk = OnSchemeRequest;
	static readonly List<WeakReference<WebKitGtkEngine>> Engines = new();
	static readonly HashSet<IntPtr> RegisteredContexts = new();
	static readonly Lazy<IntPtr> FreeFunction = new(() => NativeLibrary.GetExport(NativeLibrary.Load("libglib-2.0.so.0"), "g_free"));

	/// <inheritdoc/>
	public void SetVirtualHostNameToFolderMapping(string hostName, string folderPath, int accessKind)
	{
		if (_disposed)
			return;
		_hosts[hostName] = (Path.GetFullPath(folderPath), accessKind);
		var context = webkit_web_view_get_context(_view);
		lock (RegisteredContexts)
		{
			if (RegisteredContexts.Add(context))
			{
				webkit_web_context_register_uri_scheme(context, Scheme, Marshal.GetFunctionPointerForDelegate(SchemeThunk),
					IntPtr.Zero, IntPtr.Zero);
				MarkSchemeSecure(context);
			}
		}
	}

	/// <summary>A mapped https page is a secure context with fetch/XHR: give the scheme the same standing.</summary>
	static void MarkSchemeSecure(IntPtr context)
	{
		// WebKitSecurityManager is deprecated (2.40) and may be absent from a newer WebKitGTK: best effort.
		var getManager = Optional("webkit_web_context_get_security_manager");
		var secure = Optional("webkit_security_manager_register_uri_scheme_as_secure");
		var cors = Optional("webkit_security_manager_register_uri_scheme_as_cors_enabled");
		if (getManager == IntPtr.Zero || secure == IntPtr.Zero || cors == IntPtr.Zero)
			return;
		var manager = Marshal.GetDelegateForFunctionPointer<PtrOfPtr>(getManager)(context);
		if (manager == IntPtr.Zero)
			return;
		Marshal.GetDelegateForFunctionPointer<VoidOfPtrString>(secure)(manager, Scheme);
		Marshal.GetDelegateForFunctionPointer<VoidOfPtrString>(cors)(manager, Scheme);
	}

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate IntPtr PtrOfPtr(IntPtr value);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate void VoidOfPtrString(IntPtr manager, [MarshalAs(UnmanagedType.LPUTF8Str)] string scheme);

	/// <inheritdoc/>
	public void ClearVirtualHostNameToFolderMapping(string hostName) => _hosts.Remove(hostName);

	static void Register(WebKitGtkEngine engine)
	{
		lock (Engines)
			Engines.Add(new WeakReference<WebKitGtkEngine>(engine));
	}

	static void Unregister(WebKitGtkEngine engine)
	{
		lock (Engines)
			Engines.RemoveAll(w => !w.TryGetTarget(out var e) || ReferenceEquals(e, engine));
	}

	/// <summary>The scheme URI for a mapped http(s) <paramref name="uri"/>, or <c>null</c>.</summary>
	string? Rewrite(string uri)
	{
		if (_hosts.Count == 0 || !Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
			return null;
		if (parsed.Scheme != Uri.UriSchemeHttps && parsed.Scheme != Uri.UriSchemeHttp)
			return null;
		return _hosts.ContainsKey(parsed.Host) ? SchemePrefix + parsed.Authority + parsed.PathAndQuery + parsed.Fragment : null;
	}

	static string ReverseMap(string uri) =>
		uri.StartsWith(SchemePrefix, StringComparison.Ordinal) ? "https://" + uri.Substring(SchemePrefix.Length) : uri;

	bool TryRead(string host, out string folder, out int accessKind)
	{
		bool found = _hosts.TryGetValue(host, out var mapping);
		folder = mapping.Folder;
		accessKind = mapping.Kind;
		return found;
	}

	static void OnSchemeRequest(IntPtr request, IntPtr userData)
	{
		try
		{
			string uri = Utf8(webkit_uri_scheme_request_get_uri(request)) ?? string.Empty;
			Respond(request, uri, webkit_uri_scheme_request_get_web_view(request));
		}
		catch (Exception e)
		{
			Debug.WriteLine("WebKitGtkEngine scheme request failed: " + e);
		}
	}

	static void Respond(IntPtr request, string uri, IntPtr view)
	{
		if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
		{
			Finish(request, 400, "Bad Request", "text/plain", Array.Empty<byte>());
			return;
		}
		string folder = string.Empty;
		int accessKind = 0;
		bool mapped = false;
		lock (Engines)
		{
			// The requesting view's own mapping first; any engine mapping the host only as a fallback.
			for (int pass = 0; pass < 2 && !mapped; pass++)
			{
				foreach (var weak in Engines)
				{
					if (weak.TryGetTarget(out var engine) && (pass == 1 || engine._view == view)
						&& engine.TryRead(parsed.Host, out folder, out accessKind))
					{
						mapped = true;
						break;
					}
				}
			}
		}
		// Deny only blocks cross-origin access in WebView2; this scheme serves same-origin requests only.
		if (!mapped)
		{
			Finish(request, 403, "Forbidden", "text/plain", Array.Empty<byte>());
			return;
		}
		string relative = Uri.UnescapeDataString(parsed.AbsolutePath).TrimStart('/');
		string full = Path.GetFullPath(Path.Combine(folder, relative));
		string root = folder.EndsWith(Path.DirectorySeparatorChar) ? folder : folder + Path.DirectorySeparatorChar;
		if (!full.StartsWith(root, StringComparison.Ordinal) || !File.Exists(full))
		{
			Finish(request, 404, "Not Found", "text/plain", Array.Empty<byte>());
			return;
		}
		Finish(request, 200, "OK", ContentType(full), File.ReadAllBytes(full));
	}

	static void Finish(IntPtr request, uint status, string reason, string contentType, byte[] body)
	{
		var buffer = g_malloc((UIntPtr)Math.Max(body.Length, 1));
		Marshal.Copy(body, 0, buffer, body.Length);
		var free = FreeFunction.Value;
		var stream = g_memory_input_stream_new_from_data(buffer, (IntPtr)body.Length, free);
		var response = webkit_uri_scheme_response_new(stream, (IntPtr)body.Length);
		webkit_uri_scheme_response_set_status(response, status, reason);
		webkit_uri_scheme_response_set_content_type(response, contentType);
		webkit_uri_scheme_request_finish_with_response(request, response);
		g_object_unref(response);
		g_object_unref(stream);
	}

	static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
	{
		".html" or ".htm" => "text/html",
		".js" or ".mjs" => "text/javascript",
		".css" => "text/css",
		".json" => "application/json",
		".svg" => "image/svg+xml",
		".png" => "image/png",
		".jpg" or ".jpeg" => "image/jpeg",
		".gif" => "image/gif",
		".webp" => "image/webp",
		".ico" => "image/x-icon",
		".txt" => "text/plain",
		".xml" => "application/xml",
		".wasm" => "application/wasm",
		".woff" => "font/woff",
		".woff2" => "font/woff2",
		_ => "application/octet-stream",
	};
}
