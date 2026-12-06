using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;

namespace System.Windows.Controls;

public partial class WebBrowser
{
	const int DispENoSuchName = unchecked((int)0x80020006);
	const int DispEException = unchecked((int)0x80020009);
	const string ExternalMarker = "__gtk4ext";

	/// <summary>How long a synchronous script call waits for the page before it gives up.</summary>
	internal static TimeSpan ScriptTimeout { get; set; } = TimeSpan.FromSeconds(15);

	bool _evaluating;
	readonly System.Collections.Generic.List<Action> _postponed = new System.Collections.Generic.List<Action>();
	WebBrowserDom? _dom;
	object? _objectForScripting;
	string? _externalScriptId;

	// ── Document ──────────────────────────────────────────────────────────────

	/// <summary>
	/// A late-bound (<c>dynamic</c>) view of the loaded document, or <c>null</c> when there is none. There is no
	/// mshtml behind it: members are evaluated in the page, so <c>title</c>, <c>URL</c> (also <c>url</c>), <c>body</c>,
	/// <c>documentElement</c>, <c>getElementById(id)</c> and any other DOM property or method work, with primitive
	/// values converted to CLR values and element-like values returned as the same kind of object.
	/// </summary>
	public object? Document
	{
		get
		{
			VerifyAccess();
			return _disposed || !HasDocument ? null : new WebBrowserScriptObject(TryEvaluate, "document");
		}
	}

	bool HasDocument => _hasDocument && _ready && _engine != null;

	/// <summary>
	/// The DOM helper over the loaded page. Reads return <c>null</c> when there is no document or engine.
	/// </summary>
	public WebBrowserDom Dom => _dom ??= new WebBrowserDom(js => WebBrowserScriptValues.ToDisplayString(TryEvaluate(js)));

	// ── InvokeScript ──────────────────────────────────────────────────────────

	/// <summary>Calls the global script function <paramref name="scriptName"/> without arguments.</summary>
	public object? InvokeScript(string scriptName) => InvokeScript(scriptName, Array.Empty<object>());

	/// <summary>
	/// Calls the global function <paramref name="scriptName"/> of the loaded document with <paramref name="args"/>
	/// (JSON-encoded) and returns its result: <c>null</c>, string, bool, <c>int</c> for an integral number else
	/// <c>double</c>, <c>object[]</c> for an array, <c>Dictionary&lt;string, object?&gt;</c> for an object. Blocks the
	/// calling (GTK) thread, pumping the main loop, until the page answers (<see cref="ScriptTimeout"/>).
	/// </summary>
	/// <exception cref="ArgumentNullException"><paramref name="scriptName"/> is null or empty.</exception>
	/// <exception cref="InvalidOperationException">No document is loaded, a script call is already running, the call
	/// comes from another thread, or it comes from a <see cref="Navigating"/> handler (which runs inside the engine's
	/// callback and cannot pump the main loop; defer the call with the dispatcher).</exception>
	/// <exception cref="COMException">The function does not exist (0x80020006) or threw (0x80020009).</exception>
	public object? InvokeScript(string scriptName, params object[] args)
	{
		if (string.IsNullOrEmpty(scriptName))
			throw new ArgumentNullException(nameof(scriptName));
		ThrowIfDisposed();
		if (!HasDocument)
			throw new InvalidOperationException("The script cannot be invoked: no document is loaded.");
		args ??= Array.Empty<object>();
		var encoded = new string[args.Length];
		for (int i = 0; i < args.Length; i++)
			encoded[i] = WebBrowserScriptValues.Encode(args[i]);
		string script = "(function(n,a){var f=window[n];if(typeof f!=='function')return {k:'nf'};" +
			"try{var r=f.apply(window,a);if(r===undefined||(r&&typeof r.then==='function'))r=null;" +
			"try{JSON.stringify(r)}catch(e){r=String(r)}return {k:'ok',v:r};}" +
			"catch(e){return {k:'ex',m:String(e&&e.message||e)}}})(" +
			WebViewBridge.QuoteJs(scriptName) + ",[" + string.Join(",", encoded) + "])";
		string? json;
		try
		{
			json = Evaluate(script);
		}
		catch (TimeoutException)
		{
			throw;
		}
		catch (Exception e) when (e is not InvalidOperationException)
		{
			throw new COMException(e.Message, DispEException);
		}
		using var document = JsonDocument.Parse(json ?? "null");
		var root = document.RootElement;
		if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("k", out var kind))
			return null;
		switch (kind.GetString())
		{
			case "nf":
				throw new COMException("The script function '" + scriptName + "' does not exist.", DispENoSuchName);
			case "ex":
				throw new COMException(root.GetProperty("m").GetString(), DispEException);
			default:
				return root.TryGetProperty("v", out var value) ? WebBrowserScriptValues.FromElement(value) : null;
		}
	}

	// Evaluates in the page and waits; the JSON result. Throws InvalidOperationException when re-entered.
	string? Evaluate(string javaScript)
	{
		var engine = _engine;
		if (engine == null || !_ready)
			throw new InvalidOperationException("No browser engine is available.");
		if (_evaluating)
			throw new InvalidOperationException("A script call is already running; it cannot be re-entered.");
		if (InNavigating)
			throw new InvalidOperationException("Scripts cannot be invoked from a Navigating handler.");
		_evaluating = true;
		try
		{
			var task = engine.ExecuteScriptAsync(javaScript);
			var watch = Stopwatch.StartNew();
			while (!task.IsCompleted)
			{
				if (watch.Elapsed > ScriptTimeout)
					throw new TimeoutException("The page did not answer the script in time.");
				if (GLib.MainContext.Pending())
					GLib.MainContext.Iteration(false);
				else
					Thread.Sleep(1);
			}
			return task.GetAwaiter().GetResult();
		}
		finally
		{
			_evaluating = false;
			ReschedulePostponed();
		}
	}

	// For the DOM helpers: no engine, no document, a re-entrant call or a failing page give null.
	string? TryEvaluate(string javaScript)
	{
		VerifyAccess();
		if (_disposed || !HasDocument || _evaluating)
			return null;
		try
		{
			return Evaluate(javaScript);
		}
		catch (Exception e) when (e is TimeoutException or InvalidOperationException or AggregateException
			or COMException)
		{
			return null;
		}
	}

	// ── ObjectForScripting ────────────────────────────────────────────────────

	/// <summary>
	/// An object the page reaches as <c>window.external</c>: <c>window.external.Foo(a, b)</c> calls the public method
	/// <c>Foo</c> of this object on the UI thread. Deviation from IE: the call returns a <c>Promise</c> that resolves
	/// with the JSON-converted result (a thrown exception rejects it); properties of the object are not exposed. The
	/// object appears in documents loaded after it was set (and in the current one).
	/// </summary>
	/// <exception cref="ArgumentException">The type is not visible to COM (public, no <c>ComVisible(false)</c> on it, its declaring types or its assembly).</exception>
	public object? ObjectForScripting
	{
		get
		{
			VerifyAccess();
			return _objectForScripting;
		}
		set
		{
			ThrowIfDisposed();
			if (value != null && !IsComVisible(value.GetType()))
				throw new ArgumentException(
					"The object type must be visible to COM: public, with ComVisible not set to false.", nameof(value));
			_objectForScripting = value;
			if (_ready && _engine != null)
				_ = value != null ? RegisterExternalAsync(_engine) : UnregisterExternal(_engine);
			else if (value == null)
				_externalScriptId = null;
		}
	}

	// Marshal.IsTypeVisibleFromCom answers false everywhere but Windows, so the rule is applied here: a public type
	// whose own, declaring-type or assembly ComVisible attribute does not say false.
	internal static bool IsComVisible(Type type)
	{
		// The layer's own types are not COM-visible, as the real WPF assemblies (ComVisible(false)): a page must not
		// reach Close(), Hide() and the like through an ObjectForScripting that derives from a framework type.
		if (!type.IsVisible || type.Assembly == typeof(WebBrowser).Assembly
			|| type.Assembly == typeof(DependencyObject).Assembly)
			return false;
		for (Type? t = type; t != null; t = t.DeclaringType)
		{
			var attribute = (ComVisibleAttribute?)Attribute.GetCustomAttribute(t, typeof(ComVisibleAttribute), false);
			if (attribute != null)
				return attribute.Value;
		}
		var assembly = (ComVisibleAttribute?)Attribute.GetCustomAttribute(type.Assembly, typeof(ComVisibleAttribute));
		return assembly?.Value ?? true;
	}

	async Task RegisterExternalAsync(IWebViewEngine engine)
	{
		if (_externalScriptId != null)
			return;
		_externalScriptId = string.Empty;
		try
		{
			string id = await engine.AddScriptToExecuteOnDocumentCreatedAsync(ExternalScript).ConfigureAwait(true);
			_externalScriptId = id;
			if (_ready && !_disposed)
				_ = engine.ExecuteScriptAsync(ExternalScript);
		}
		catch (Exception)
		{
			_externalScriptId = null;
		}
	}

	Task UnregisterExternal(IWebViewEngine engine)
	{
		var id = _externalScriptId;
		_externalScriptId = null;
		if (!string.IsNullOrEmpty(id))
			engine.RemoveScriptToExecuteOnDocumentCreated(id);
		return Task.CompletedTask;
	}

	const string ExternalScript = @"(function () {
  var wv = window.chrome && window.chrome.webview;
  if (!wv || window.__gtk4ext) { return; }
  var seq = 0, pending = {};
  wv.addEventListener('message', function (e) {
    var d = e.data;
    if (!d || !d.__gtk4ext) { return; }
    var p = pending[d.id];
    if (!p) { return; }
    delete pending[d.id];
    if (d.ok) { p.res(d.value); } else { p.rej(new Error(d.error)); }
  });
  var ext = new Proxy({}, { get: function (t, name) {
    if (typeof name !== 'string' || name === 'then') { return undefined; }
    return function () {
      var args = Array.prototype.slice.call(arguments);
      return new Promise(function (res, rej) {
        var id = ++seq;
        pending[id] = { res: res, rej: rej };
        wv.postMessage({ __gtk4ext: 1, id: id, method: name, args: args });
      });
    };
  } });
  window.__gtk4ext = true;
  try { Object.defineProperty(window, 'external', { value: ext, configurable: true }); }
  catch (e) { try { window.external = ext; } catch (e2) { } }
})();";

	void OnWebMessage(object? sender, WebViewMessageArgs e)
	{
		var target = _objectForScripting;
		if (target == null || _engine == null)
			return;
		JsonDocument document;
		try
		{
			document = JsonDocument.Parse(e.Json);
		}
		catch (JsonException)
		{
			return;
		}
		using (document)
		{
			var root = document.RootElement;
			if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(ExternalMarker, out _)
				|| !root.TryGetProperty("id", out var id) || !root.TryGetProperty("method", out var method))
				return;
			string idText = id.GetRawText();
			string methodName = method.GetString() ?? string.Empty;
			var arguments = root.TryGetProperty("args", out var a) && a.ValueKind == JsonValueKind.Array
				? a.Clone()
				: default;
			// Run after the engine callback returned: the method may call InvokeScript, which pumps the main loop.
			Defer(() => RunExternal(target, idText, methodName, arguments));
		}
	}

	void RunExternal(object target, string idText, string methodName, JsonElement arguments)
	{
		string response;
		try
		{
			object? result = InvokeExternal(target, methodName, arguments);
			response = "{\"" + ExternalMarker + "\":1,\"id\":" + idText + ",\"ok\":true,\"value\":"
				+ SerializeResult(result) + "}";
		}
		catch (Exception ex)
		{
			if (ex is TargetInvocationException { InnerException: { } inner })
				ex = inner;
			response = "{\"" + ExternalMarker + "\":1,\"id\":" + idText + ",\"ok\":false,\"error\":"
				+ JsonSerializer.Serialize(ex.Message) + "}";
		}
		_engine?.PostWebMessageAsJson(response);
	}

	static string SerializeResult(object? result)
	{
		if (result == null)
			return "null";
		try
		{
			return JsonSerializer.Serialize(result, result.GetType());
		}
		catch (Exception)
		{
			return JsonSerializer.Serialize(result.ToString());
		}
	}

	static object? InvokeExternal(object target, string name, JsonElement arguments)
	{
		int count = arguments.ValueKind == JsonValueKind.Array ? arguments.GetArrayLength() : 0;
		MethodInfo? chosen = null;
		foreach (var comparison in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
		{
			foreach (var method in target.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
			{
				if (method.DeclaringType == typeof(object) || method.IsSpecialName || method.IsGenericMethodDefinition
					|| !string.Equals(method.Name, name, comparison) || method.GetParameters().Length != count
					|| !IsComVisible(method.DeclaringType!)
					|| Attribute.GetCustomAttribute(method, typeof(ComVisibleAttribute), true) is ComVisibleAttribute
						{ Value: false })
					continue;
				chosen = method;
				break;
			}
			if (chosen != null)
				break;
		}
		if (chosen == null)
			throw new MissingMethodException(target.GetType().Name, name);
		var parameters = chosen.GetParameters();
		var values = new object?[count];
		for (int i = 0; i < count; i++)
		{
			var element = arguments[i];
			values[i] = parameters[i].ParameterType == typeof(object)
				? WebBrowserScriptValues.FromElement(element)
				: JsonSerializer.Deserialize(element.GetRawText(), parameters[i].ParameterType);
		}
		return chosen.Invoke(target, values);
	}
}
