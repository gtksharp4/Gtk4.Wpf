using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Wpf = System.Windows;

namespace Windows.UI.Xaml.Controls;

// AddWebAllowedObject. The engines cannot project a managed object into a page, so the page gets a proxy named
// like the object whose methods post a message to the host. Deviation from UWP: a call is asynchronous (it returns a
// Promise that resolves with the JSON-converted result, or rejects with the exception message), and properties and
// events of the object are not reachable.
public sealed partial class WebView
{
	const string AllowedKey = "__gtk4web";

	readonly Dictionary<string, object> _allowedObjects = new Dictionary<string, object>(StringComparer.Ordinal);
	readonly Dictionary<string, string> _allowedScripts = new Dictionary<string, string>(StringComparer.Ordinal);

	/// <summary>
	/// Makes the public methods of <paramref name="pObject"/> callable from script as <c>window.name.method(...)</c> in
	/// documents loaded afterwards. UWP requires <c>[AllowForWeb]</c> types and the manifest's content URI rules; neither
	/// is checked here, so every page the view shows can call the object.
	/// </summary>
	public void AddWebAllowedObject(string name, object pObject)
	{
		if (name == null)
			throw new ArgumentNullException(nameof(name));
		if (pObject == null)
			throw new ArgumentNullException(nameof(pObject));
		if (!IsScriptIdentifier(name))
			throw new ArgumentException("The name is not a script identifier.", nameof(name));
		_allowedObjects[name] = pObject;
		if (_ready && _engine != null)
			_ = RegisterAllowedObjectsAsync(_engine);
	}

	static bool IsScriptIdentifier(string name) =>
		name.Length > 0 && (char.IsLetter(name[0]) || name[0] == '_' || name[0] == '$')
		&& name.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '$');

	// Installs a document-created script for every name that has none yet, and runs it in the current document.
	async Task RegisterAllowedObjectsAsync(IWebViewEngine engine)
	{
		while (true)
		{
			var names = _allowedObjects.Keys.Where(n => !_allowedScripts.ContainsKey(n)).ToArray();
			if (names.Length == 0 || !ReferenceEquals(engine, _engine))
				return;
			foreach (var name in names)
			{
				_allowedScripts[name] = string.Empty;
				string script = AllowedScript(name);
				try
				{
					string id = await engine.AddScriptToExecuteOnDocumentCreatedAsync(script).ConfigureAwait(true);
					if (!ReferenceEquals(engine, _engine))
						return;
					_allowedScripts[name] = id;
					if (_ready)
						_ = engine.ExecuteScriptAsync(script);
				}
				catch (Exception)
				{
					_allowedScripts.Remove(name);
					return;
				}
			}
		}
	}

	static string AllowedScript(string name)
	{
		string quoted = WebViewBridge.QuoteJs(name);
		return "(function () {\n  var wv = window.chrome && window.chrome.webview, NAME = " + quoted + ";\n" +
			"  if (!wv || (window.__gtk4allowed && window.__gtk4allowed[NAME])) { return; }\n" +
			"  (window.__gtk4allowed = window.__gtk4allowed || {})[NAME] = true;\n" +
			"  var seq = 0, pending = {};\n" +
			"  wv.addEventListener('message', function (e) {\n" +
			"    var d = e.data;\n" +
			"    if (!d || d." + AllowedKey + " !== NAME) { return; }\n" +
			"    var p = pending[d.id]; if (!p) { return; } delete pending[d.id];\n" +
			"    if (d.ok) { p.res(d.value); } else { p.rej(new Error(d.error)); }\n" +
			"  });\n" +
			"  var proxy = new Proxy({}, { get: function (t, m) {\n" +
			"    if (typeof m !== 'string' || m === 'then') { return undefined; }\n" +
			"    return function () {\n" +
			"      var args = Array.prototype.slice.call(arguments);\n" +
			"      return new Promise(function (res, rej) {\n" +
			"        var id = ++seq; pending[id] = { res: res, rej: rej };\n" +
			"        wv.postMessage({ " + AllowedKey + ": NAME, id: id, method: m, args: args });\n" +
			"      });\n" +
			"    };\n" +
			"  } });\n" +
			"  try { Object.defineProperty(window, NAME, { value: proxy, configurable: true }); } catch (e) { }\n" +
			"})();";
	}

	// A message that calls an allowed object; true when it was one (handled or refused).
	bool TryHandleAllowedCall(WebViewMessageArgs e)
	{
		if (_allowedObjects.Count == 0 || !e.Json.Contains(AllowedKey, StringComparison.Ordinal))
			return false;
		JsonDocument document;
		try
		{
			document = JsonDocument.Parse(e.Json);
		}
		catch (JsonException)
		{
			return false;
		}
		using (document)
		{
			var root = document.RootElement;
			if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(AllowedKey, out var nameElement)
				|| nameElement.ValueKind != JsonValueKind.String
				|| !root.TryGetProperty("id", out var id) || !root.TryGetProperty("method", out var method))
				return false;
			string name = nameElement.GetString()!;
			if (!_allowedObjects.TryGetValue(name, out var target))
				return true;
			string idText = id.GetRawText();
			string methodName = method.GetString() ?? string.Empty;
			var arguments = root.TryGetProperty("args", out var a) && a.ValueKind == JsonValueKind.Array
				? a.Clone()
				: default;
			// Run after the engine's callback has returned.
			global::System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(
				new Action(() => _ = CallAllowedAsync(name, target, idText, methodName, arguments)));
			return true;
		}
	}

	async Task CallAllowedAsync(string name, object target, string idText, string methodName, JsonElement arguments)
	{
		string response;
		try
		{
			object? result = InvokeAllowed(target, methodName, arguments);
			if (result is Task task)
			{
				await task.ConfigureAwait(true);
				var type = task.GetType();
				result = type.IsGenericType && type.GetProperty("Result") is { } property
					&& property.PropertyType.FullName != "System.Threading.Tasks.VoidTaskResult"
					? property.GetValue(task)
					: null;
			}
			response = "{\"" + AllowedKey + "\":" + JsonSerializer.Serialize(name) + ",\"id\":" + idText
				+ ",\"ok\":true,\"value\":" + Serialize(result) + "}";
		}
		catch (Exception ex)
		{
			if (ex is TargetInvocationException { InnerException: { } inner })
				ex = inner;
			response = "{\"" + AllowedKey + "\":" + JsonSerializer.Serialize(name) + ",\"id\":" + idText
				+ ",\"ok\":false,\"error\":" + JsonSerializer.Serialize(ex.Message) + "}";
		}
		_engine?.PostWebMessageAsJson(response);
	}

	static string Serialize(object? result)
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

	// The public method of the object the script named: exact case first, then ignoring case (WinRT names are
	// camel-cased in script), the argument count deciding the overload. Methods of the object and of the layer's own
	// types are not reachable.
	static object? InvokeAllowed(object target, string name, JsonElement arguments)
	{
		int count = arguments.ValueKind == JsonValueKind.Array ? arguments.GetArrayLength() : 0;
		MethodInfo? chosen = null;
		foreach (var comparison in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
		{
			chosen = target.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault(m =>
				!m.IsSpecialName && !m.IsGenericMethodDefinition && string.Equals(m.Name, name, comparison)
				&& m.GetParameters().Length == count && !IsFrameworkType(m.DeclaringType!));
			if (chosen != null)
				break;
		}
		if (chosen == null)
			throw new MissingMethodException(target.GetType().Name, name);
		var parameters = chosen.GetParameters();
		var values = new object?[count];
		for (int i = 0; i < count; i++)
			values[i] = JsonSerializer.Deserialize(arguments[i].GetRawText(), parameters[i].ParameterType);
		return chosen.Invoke(target, values);
	}

	static bool IsFrameworkType(Type type) =>
		type.Assembly == typeof(WebView).Assembly || type.Assembly == typeof(Wpf.DependencyObject).Assembly
		|| type.Assembly == typeof(object).Assembly;

	void ReleaseAllowedScripts() => _allowedScripts.Clear();
}
