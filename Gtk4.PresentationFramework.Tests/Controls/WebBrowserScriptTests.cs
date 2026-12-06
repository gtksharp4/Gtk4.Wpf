using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Controls;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>InvokeScript, Document, Dom and ObjectForScripting of <see cref="WebBrowser"/> against a fake engine.</summary>
public class WebBrowserScriptTests : IDisposable
{
	public class Host
	{
		public int Add(int a, int b) => a + b;

		public string Echo(string s) => s;

		public void Nothing()
		{
		}

		public string Boom() => throw new InvalidOperationException("boom");

		public string Prop { get; set; } = "p";

		public T Generic<T>(T value) => value;

		[System.Runtime.InteropServices.ComVisible(false)]
		public string Secret() => "secret";

		public string Reenter(WebBrowser browser) => (string)browser.InvokeScript("f")!;
	}

	[System.Runtime.InteropServices.ComVisible(true)]
	public class WindowHost : System.Windows.Window
	{
		public string Own() => "own";
	}

	[System.Runtime.InteropServices.ComVisible(false)]
	public class Hidden
	{
	}

	readonly WebBrowserFakeScope _scope = new WebBrowserFakeScope();
	readonly Action<Action> _scheduler = WebBrowser.Scheduler;
	readonly WebBrowser _wb = new WebBrowser();

	public WebBrowserScriptTests()
	{
		WebBrowser.Scheduler = action => action();
		_wb.Navigate(new Uri("https://example.org/"));
	}

	public void Dispose()
	{
		WebBrowser.Scheduler = _scheduler;
		_wb.Dispose();
		_scope.Dispose();
	}

	FakeWebViewEngine Engine => _scope.Engine;

	static string Ok(string value) => "{\"k\":\"ok\",\"v\":" + value + "}";

	// ── InvokeScript ──────────────────────────────────────────────────────────

	[Fact]
	public void InvokeScript_without_a_document_throws_InvalidOperationException()
	{
		using var wb = new WebBrowser();
		Assert.Throws<InvalidOperationException>(() => wb.InvokeScript("f"));
	}

	[Fact]
	public void InvokeScript_checks_the_name()
	{
		Assert.Throws<ArgumentNullException>(() => _wb.InvokeScript(null!));
		Assert.Throws<ArgumentNullException>(() => _wb.InvokeScript(string.Empty, 1));
	}

	[Fact]
	public void InvokeScript_sends_the_name_and_the_json_encoded_arguments()
	{
		Engine.ScriptResult = _ => Ok("null");
		_wb.InvokeScript("doIt", "a\"b", 3, 1.5, true, null!);
		var script = Engine.Scripts[^1];
		Assert.Contains("\"doIt\"", script);
		Assert.EndsWith("[\"a\\\"b\",3,1.5,true,null])", script);
		_wb.InvokeScript("noArgs");
		Assert.EndsWith(",[])", Engine.Scripts[^1]);
	}

	public static IEnumerable<object?[]> Results()
	{
		yield return new object?[] { "null", null };
		yield return new object?[] { "\"text\"", "text" };
		yield return new object?[] { "42", 42 };
		yield return new object?[] { "-7", -7 };
		yield return new object?[] { "1.5", 1.5 };
		yield return new object?[] { "3000000000", 3000000000d };
		yield return new object?[] { "true", true };
		yield return new object?[] { "false", false };
	}

	[Theory]
	[MemberData(nameof(Results))]
	public void InvokeScript_converts_the_json_result(string json, object? expected)
	{
		Engine.ScriptResult = _ => Ok(json);
		Assert.Equal(expected, _wb.InvokeScript("f"));
	}

	[Fact]
	public void InvokeScript_converts_arrays_and_objects()
	{
		Engine.ScriptResult = _ => Ok("[1,\"a\",[true]]");
		var array = Assert.IsType<object?[]>(_wb.InvokeScript("f"));
		Assert.Equal(1, array[0]);
		Assert.Equal("a", array[1]);
		Assert.Equal(new object?[] { true }, Assert.IsType<object?[]>(array[2]));
		Engine.ScriptResult = _ => Ok("{\"a\":1,\"b\":{\"c\":null}}");
		var map = Assert.IsType<Dictionary<string, object?>>(_wb.InvokeScript("f"));
		Assert.Equal(1, map["a"]);
		Assert.Null(Assert.IsType<Dictionary<string, object?>>(map["b"])["c"]);
	}

	[Fact]
	public void InvokeScript_reports_an_unknown_function_and_a_script_exception_as_COMException()
	{
		Engine.ScriptResult = _ => "{\"k\":\"nf\"}";
		var missing = Assert.Throws<COMException>(() => _wb.InvokeScript("nope"));
		Assert.Equal(unchecked((int)0x80020006), missing.ErrorCode);
		Engine.ScriptResult = _ => "{\"k\":\"ex\",\"m\":\"bad\"}";
		var thrown = Assert.Throws<COMException>(() => _wb.InvokeScript("f"));
		Assert.Equal(unchecked((int)0x80020009), thrown.ErrorCode);
		Assert.Equal("bad", thrown.Message);
	}

	[Fact]
	public void InvokeScript_cannot_be_reentered()
	{
		Exception? inner = null;
		Engine.ScriptResult = _ =>
		{
			inner = Record.Exception(() => _wb.InvokeScript("again"));
			return Ok("null");
		};
		_wb.InvokeScript("f");
		Assert.IsType<InvalidOperationException>(inner);
	}

	// ── Dom / Document ────────────────────────────────────────────────────────

	[Fact]
	public void Dom_evaluates_through_the_engine()
	{
		Engine.ScriptResult = _ => "\"page title\"";
		Assert.Equal("page title", _wb.Dom.Title);
		Assert.Equal("document.title", Engine.Scripts[^1]);
		Engine.ScriptResult = _ => "12";
		Assert.Equal("12", _wb.Dom.Evaluate("6*2"));
		Engine.ScriptResult = _ => "null";
		Assert.Null(_wb.Dom.Title);
	}

	[Fact]
	public void Document_is_null_without_a_document_and_late_bound_with_one()
	{
		using var wb = new WebBrowser();
		Assert.Null(wb.Document);
		Engine.ScriptResult = s => s.Contains("[\"title\"]") ? "{\"v\":\"T\"}" : "{\"o\":1}";
		dynamic document = _wb.Document!;
		Assert.NotNull((object)document);
		Assert.Equal("T", (string)document.title);
		Assert.Contains("document", Engine.Scripts[^1]);
		dynamic body = document.body;
		_ = (object?)body.innerHTML;
		Assert.Contains("var o=document[\"body\"];", Engine.Scripts[^1]);
		Assert.NotNull((object)body);
	}

	[Fact]
	public void Document_url_maps_to_URL_and_elements_support_get_set_and_calls()
	{
		Engine.ScriptResult = s => s.Contains("o[\"URL\"]") ? "{\"v\":\"https://example.org/\"}" : "{\"o\":1}";
		dynamic document = _wb.Document!;
		Assert.Equal("https://example.org/", (string)document.url);
		dynamic element = document.getElementById("x");
		element.value = "typed";
		Assert.Contains("var o=document[\"getElementById\"](\"x\");", Engine.Scripts[^1]);
		Assert.Contains("o[\"value\"]=\"typed\"", Engine.Scripts[^1]);
		element.click();
		Assert.Contains("[\"click\"]", Engine.Scripts[^1]);
	}

	[Fact]
	public void A_missing_method_is_a_binder_error()
	{
		Engine.ScriptResult = _ => "{\"x\":1}";
		dynamic document = _wb.Document!;
		Assert.ThrowsAny<Exception>(() => document.nothingHere());
	}

	// ── ObjectForScripting ────────────────────────────────────────────────────

	[Fact]
	public void ObjectForScripting_requires_a_COM_visible_type()
	{
		Assert.Null(_wb.ObjectForScripting);
		var ex = Assert.Throws<ArgumentException>(() => _wb.ObjectForScripting = new Hidden());
		Assert.Equal("value", ex.ParamName);
		var host = new Host();
		_wb.ObjectForScripting = host;
		Assert.Same(host, _wb.ObjectForScripting);
		_wb.ObjectForScripting = null;
		Assert.Null(_wb.ObjectForScripting);
	}

	[Fact]
	public void ObjectForScripting_registers_the_window_external_script_for_new_and_current_documents()
	{
		_wb.ObjectForScripting = new Host();
		Assert.Contains(Engine.AddedScripts.Values, s => s.Contains("'external'"));
		Assert.Contains(Engine.Scripts, s => s.Contains("'external'"));
		_wb.ObjectForScripting = null;
		Assert.Empty(Engine.AddedScripts);
	}

	[Fact]
	public void ObjectForScripting_set_before_the_engine_started_is_registered_before_the_queue_runs()
	{
		using var scope = new WebBrowserFakeScope(deferInit: true);
		using var wb = new WebBrowser();
		wb.ObjectForScripting = new Host();
		wb.Navigate(new Uri("https://example.org/"));
		scope.Engine.InitializeGate!.SetResult(null);
		Assert.Single(scope.Engine.AddedScripts);
		Assert.Contains("Navigate https://example.org/", scope.Engine.Calls);
	}

	string Call(string method, string argsJson, int id = 1)
	{
		Engine.Posted.Clear();
		Engine.RaiseMessage("https://example.org/",
			"{\"__gtk4ext\":1,\"id\":" + id + ",\"method\":\"" + method + "\",\"args\":" + argsJson + "}", null);
		return Assert.Single(Engine.Posted).Substring("json:".Length);
	}

	[Fact]
	public void A_window_external_call_invokes_the_public_method_with_converted_arguments()
	{
		_wb.ObjectForScripting = new Host();
		Assert.Equal("{\"__gtk4ext\":1,\"id\":1,\"ok\":true,\"value\":5}", Call("Add", "[2,3]"));
		Assert.Equal("{\"__gtk4ext\":1,\"id\":2,\"ok\":true,\"value\":\"hi\"}", Call("echo", "[\"hi\"]", 2));
		Assert.Equal("{\"__gtk4ext\":1,\"id\":3,\"ok\":true,\"value\":null}", Call("Nothing", "[]", 3));
	}

	[Fact]
	public void A_window_external_call_reports_unknown_methods_bad_arguments_and_exceptions()
	{
		_wb.ObjectForScripting = new Host();
		using (var missing = JsonDocument.Parse(Call("Nope", "[]")))
			Assert.False(missing.RootElement.GetProperty("ok").GetBoolean());
		using (var bad = JsonDocument.Parse(Call("Add", "[\"x\",1]")))
			Assert.False(bad.RootElement.GetProperty("ok").GetBoolean());
		using (var boom = JsonDocument.Parse(Call("Boom", "[]")))
		{
			Assert.False(boom.RootElement.GetProperty("ok").GetBoolean());
			Assert.Equal("boom", boom.RootElement.GetProperty("error").GetString());
		}
	}

	[Fact]
	public void A_window_external_call_cannot_reach_inherited_framework_accessor_or_hidden_methods()
	{
		_wb.ObjectForScripting = new Host();
		foreach (var (method, args) in new[]
		{
			("get_Prop", "[]"), ("set_Prop", "[\"x\"]"), ("Secret", "[]"), ("Generic", "[1]"), ("GetType", "[]"),
		})
		{
			using var reply = JsonDocument.Parse(Call(method, args));
			Assert.False(reply.RootElement.GetProperty("ok").GetBoolean());
		}
	}

	[Fact]
	public void A_window_external_call_on_a_Window_subclass_reaches_only_its_own_methods()
	{
		var window = new WindowHost();
		_wb.ObjectForScripting = window;
		using (var own = JsonDocument.Parse(Call("Own", "[]")))
			Assert.True(own.RootElement.GetProperty("ok").GetBoolean());
		foreach (var method in new[] { "Close", "Hide", "Show", "Activate", "ClearValue" })
		{
			using var reply = JsonDocument.Parse(Call(method, "[]"));
			Assert.False(reply.RootElement.GetProperty("ok").GetBoolean());
		}
	}

	[Fact]
	public void A_window_external_method_runs_after_the_engine_callback_and_may_call_InvokeScript()
	{
		var queue = new System.Collections.Generic.Queue<Action>();
		WebBrowser.Scheduler = queue.Enqueue;
		_wb.ObjectForScripting = new Host();
		Engine.ScriptResult = _ => Ok("\"from-page\"");
		Engine.Posted.Clear();
		Engine.RaiseMessage("x", "{\"__gtk4ext\":1,\"id\":9,\"method\":\"Echo\",\"args\":[\"a\"]}", null);
		Assert.Empty(Engine.Posted);
		Assert.Single(queue);
		queue.Dequeue()();
		Assert.Single(Engine.Posted);
	}

	public class CallbackHost
	{
		public WebBrowser? Browser { get; set; }

		public string Back() => (string)Browser!.InvokeScript("inner")!;
	}

	[Fact]
	public void A_window_external_call_reached_during_InvokeScript_waits_until_it_returned()
	{
		var queue = new System.Collections.Generic.Queue<Action>();
		WebBrowser.Scheduler = queue.Enqueue;
		_wb.ObjectForScripting = new CallbackHost { Browser = _wb };
		Engine.Posted.Clear();
		Engine.RaiseMessage("x", "{\"__gtk4ext\":1,\"id\":3,\"method\":\"Back\",\"args\":[]}", null);
		Assert.Single(queue);
		// The outer call's pump runs the deferred external call (as the GLib idle would during the wait).
		Engine.ScriptResult = s =>
		{
			if (s.Contains("outer") && queue.Count > 0)
				queue.Dequeue()();
			return s.Contains("inner") ? Ok("\"in\"") : Ok("\"out\"");
		};

		Assert.Equal("out", _wb.InvokeScript("outer"));
		Assert.Empty(Engine.Posted);
		Assert.Single(queue);
		queue.Dequeue()();
		var reply = Assert.Single(Engine.Posted);
		Assert.Contains("\"in\"", reply);
		Assert.DoesNotContain("re-entered", reply);
	}

	[Fact]
	public void InvokeScript_from_a_Navigating_handler_throws_at_once()
	{
		Exception? caught = null;
		_wb.Navigating += (s, e) =>
		{
			try
			{
				_wb.InvokeScript("f");
			}
			catch (Exception ex)
			{
				caught = ex;
			}
		};
		_wb.Navigate(new Uri("https://example.org/again"));
		Assert.IsType<InvalidOperationException>(caught);
	}

	[Fact]
	public void Members_verify_the_calling_thread()
	{
		var original = System.Windows.Threading.Dispatcher.IsOnDispatcherThread;
		System.Windows.Threading.Dispatcher.IsOnDispatcherThread = () => false;
		try
		{
			Assert.Throws<InvalidOperationException>(() => _wb.InvokeScript("f"));
			Assert.Throws<InvalidOperationException>(() => _wb.Document);
			Assert.Throws<InvalidOperationException>(() => _wb.Navigate(new Uri("https://example.org/")));
			Assert.Throws<InvalidOperationException>(() => _wb.GoBack());
			Assert.Throws<InvalidOperationException>(() => _wb.Source);
			Assert.Throws<InvalidOperationException>(() => _wb.ObjectForScripting);
		}
		finally
		{
			System.Windows.Threading.Dispatcher.IsOnDispatcherThread = original;
		}
	}

[Fact]
	public void A_document_element_cannot_be_passed_as_a_script_argument()
	{
		Engine.ScriptResult = _ => "{\"o\":1}";
		dynamic document = _wb.Document!;
		object element = document.createElement("div");
		Assert.Throws<ArgumentException>(() => _wb.InvokeScript("f", element));
	}

	[Fact]
	public void Other_web_messages_are_ignored()
	{
		_wb.ObjectForScripting = new Host();
		Engine.Posted.Clear();
		Engine.RaiseMessage("x", "{\"hello\":1}", null);
		Engine.RaiseMessage("x", "\"text\"", "text");
		Assert.Empty(Engine.Posted);
	}
}
