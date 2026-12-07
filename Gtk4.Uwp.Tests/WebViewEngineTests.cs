using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Gtk4.WinUI.Tests;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.Uwp.Tests;

/// <summary>
/// The UWP <c>WebView</c> on the real engine (Edge on Windows, WebKitGTK on Linux). Skipped where it is missing, unless
/// <c>GTK4_REQUIRE_WEBVIEW</c> is set (the CI scripts set it), which turns the skip into a failure. The engines render
/// inside the test toplevel, no browser window opens.
/// </summary>
public sealed class WebViewEngineTests : GtkTestBase
{
	static readonly string RunRoot = System.IO.Path.Combine(
		System.IO.Path.GetTempPath(), "gtk4-uwp-wv-tests-" + Environment.ProcessId);

	static WebViewEngineTests()
	{
		Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", System.IO.Path.Combine(RunRoot, "profile"));
		AppDomain.CurrentDomain.ProcessExit += (s, e) =>
		{
			try
			{
				System.IO.Directory.Delete(RunRoot, true);
			}
			catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
			{
			}
		};
	}

	sealed class Page : IDisposable
	{
		public Page()
		{
			Web = new WebView();
			Window = Window.Current;
			Window.NoActivate = true;
			Window.Content = Web;
			Window.Activate();
			Assert.True(Pump(() => Web.Peer.IsLoaded), "The view was not shown.");
		}

		public WebView Web { get; }

		public Window Window { get; }

		public bool Load(Action start)
		{
			bool done = false;
			global::Windows.Foundation.TypedEventHandler<WebView, WebViewNavigationCompletedEventArgs> handler =
				(s, e) => done = true;
			Web.NavigationCompleted += handler;
			start();
			bool ok = Pump(() => done, 30000);
			Web.NavigationCompleted -= handler;
			return ok;
		}

		public void Dispose() => Window.Close();
	}

	static Page Open()
	{
		var probe = WebViewEngines.Probe();
		if (!probe.IsAvailable)
		{
			Assert.False(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GTK4_REQUIRE_WEBVIEW")),
				probe.Reason + " (GTK4_REQUIRE_WEBVIEW is set, so this is a failure.)");
			Assert.Skip(probe.Reason);
		}
		return new Page();
	}

	[Fact]
	public void NavigateToString_completes_and_InvokeScriptAsync_evaluates()
	{
		Run(() =>
		{
			using var page = Open();
			var events = new List<string>();
			page.Web.NavigationStarting += (s, e) => events.Add("starting");
			page.Web.DOMContentLoaded += (s, e) => events.Add("dom");
			Assert.True(page.Load(() => page.Web.NavigateToString(
				"<html><head><title>Hello</title></head><body>x</body></html>")));
			Assert.Contains("starting", events);
			Assert.True(Pump(() => page.Web.DocumentTitle == "Hello"));
			var result = page.Web.InvokeScriptAsync("eval", new[] { "1 + 2" }).AsTask();
			Assert.True(Pump(() => result.IsCompleted, 20000));
			Assert.Equal("3", result.Result);
			var text = page.Web.InvokeScriptAsync("eval", new[] { "document.body.textContent" }).AsTask();
			Assert.True(Pump(() => text.IsCompleted, 20000));
			Assert.Equal("x", text.Result);
			var undefined = page.Web.InvokeScriptAsync("eval", new[] { "undefined" }).AsTask();
			Assert.True(Pump(() => undefined.IsCompleted, 20000));
			Assert.Equal(string.Empty, undefined.Result);
		});
	}

	[Fact]
	public void NavigateToLocalStreamUri_loads_the_page_and_its_script_through_the_resolver()
	{
		Run(() =>
		{
			using var page = Open();
			var resolver = new WebViewLocalStreamTests.Resolver(new Dictionary<string, string>
			{
				["/app/index.html"] = "<html><head><title>start</title><script src=\"js/set.js\"></script></head>"
					+ "<body>local</body></html>",
				["/app/js/set.js"] = "document.title = 'from resolver';",
			});
			var entry = page.Web.BuildLocalStreamUri("app", "app/index.html");
			Assert.True(page.Load(() => page.Web.NavigateToLocalStreamUri(entry, resolver)));
			Assert.True(Pump(() => page.Web.DocumentTitle == "from resolver"),
				$"The title is '{page.Web.DocumentTitle}'.");
			Assert.Equal(entry, page.Web.Source);
			var text = page.Web.InvokeScriptAsync("eval", new[] { "document.body.textContent" }).AsTask();
			Assert.True(Pump(() => text.IsCompleted, 20000));
			Assert.Equal("local", text.Result);
		});
	}

	[Fact]
	public void An_allowed_object_is_callable_from_the_page_as_a_promise()
	{
		Run(() =>
		{
			using var page = Open();
			page.Web.AddWebAllowedObject("calc", new WebViewLocalStreamTests.Calculator());
			Assert.True(page.Load(() => page.Web.NavigateToString("<html><body>x</body></html>")));
			var result = page.Web.InvokeScriptAsync("eval", new[]
			{
				"window.calc.add(2, 40).then(function (v) { document.title = 'sum ' + v; }); 'sent'",
			}).AsTask();
			Assert.True(Pump(() => result.IsCompleted, 20000));
			Assert.True(Pump(() => page.Web.DocumentTitle == "sum 42", 20000), $"Title '{page.Web.DocumentTitle}'.");
			var failure = page.Web.InvokeScriptAsync("eval", new[]
			{
				"window.calc.fail().catch(function (e) { document.title = 'err ' + e.message; }); 'sent'",
			}).AsTask();
			Assert.True(Pump(() => failure.IsCompleted, 20000));
			Assert.True(Pump(() => page.Web.DocumentTitle == "err nope", 20000), $"Title '{page.Web.DocumentTitle}'.");
		});
	}

	[Fact]
	public void InvokeScriptAsync_calls_a_page_function_and_a_script_error_faults()
	{
		Run(() =>
		{
			using var page = Open();
			Assert.True(page.Load(() => page.Web.NavigateToString(
				"<script>function add(a, b) { return Number(a) + Number(b); } " +
				"var app = { name: function (n) { return 'hi ' + n; } };</script>")));
			var sum = page.Web.InvokeScriptAsync("add", new[] { "2", "40" }).AsTask();
			Assert.True(Pump(() => sum.IsCompleted, 20000));
			Assert.Equal("42", sum.Result);
			var dotted = page.Web.InvokeScriptAsync("app.name", new[] { "there" }).AsTask();
			Assert.True(Pump(() => dotted.IsCompleted, 20000));
			Assert.Equal("hi there", dotted.Result);
			var missing = page.Web.InvokeScriptAsync("doesNotExist", Array.Empty<string>()).AsTask();
			Assert.True(Pump(() => missing.IsCompleted, 20000));
			Assert.True(missing.IsFaulted);
		});
	}

	[Fact]
	public void window_external_notify_raises_ScriptNotify_for_string_content()
	{
		Run(() =>
		{
			using var page = Open();
			var values = new List<string>();
			page.Web.ScriptNotify += (s, e) => values.Add(e.Value);
			Assert.True(page.Load(() => page.Web.NavigateToString(
				"<script>window.external.notify('from string content');</script>")));
			Assert.True(Pump(() => values.Count > 0, 20000), "No ScriptNotify arrived.");
			Assert.Equal("from string content", values[0]);
		});
	}

	[Fact]
	public void A_file_page_may_notify()
	{
		Run(() =>
		{
			using var page = Open();
			string dir = System.IO.Directory.CreateTempSubdirectory("uwpwv").FullName;
			try
			{
				string file = System.IO.Path.Combine(dir, "n.html");
				System.IO.File.WriteAllText(file,
					"<html><body><script>window.external.notify('file page');</script></body></html>");
				var values = new List<string>();
				page.Web.ScriptNotify += (s, e) => values.Add(e.Value);
				Assert.True(page.Load(() => page.Web.Navigate(new Uri(file))));
				Assert.True(Pump(() => values.Count > 0, 20000), "A file page did not notify.");
				Assert.Equal("file page", values[0]);
			}
			finally
			{
				System.IO.Directory.Delete(dir, true);
			}
		});
	}
}
