using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Web.Engines;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// <see cref="WebBrowser"/> on the real engine of the OS (Edge WebView2, WebKitGTK, WKWebView) inside a real, never
/// activated window. Skipped where the engine is missing, unless GTK4_REQUIRE_WEBVIEW is set (the CI scripts set it).
/// </summary>
public class WebBrowserRealEngineTests : WpfGtkTestBase
{
	static readonly string RunRoot = Path.Combine(Path.GetTempPath(), "gtk4-wpf-wb-tests-" + Environment.ProcessId);

	static WebBrowserRealEngineTests()
	{
		Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", Path.Combine(RunRoot, "profile"));
		AppDomain.CurrentDomain.ProcessExit += (s, e) =>
		{
			try
			{
				Directory.Delete(RunRoot, true);
			}
			catch (Exception)
			{
				// The browser process may still hold the folder; the temp cleaner takes it.
			}
		};
	}

	public WebBrowserRealEngineTests()
	{
		var availability = WebViewEngines.Probe();
		if (availability.IsAvailable)
			return;
		Assert.False(
			!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GTK4_REQUIRE_WEBVIEW")),
			availability.Reason + " (GTK4_REQUIRE_WEBVIEW is set, so this is a failure rather than a skip.)");
		Assert.Skip(availability.Reason);
	}

	sealed class Page : IDisposable
	{
		public readonly Window Window;
		public readonly WebBrowser Browser = new WebBrowser();
		public readonly List<string> Events = new List<string>();

		public Page()
		{
			Browser.Navigating += (s, e) => Events.Add("Navigating");
			Browser.Navigated += (s, e) => Events.Add("Navigated");
			Browser.LoadCompleted += (s, e) => Events.Add("LoadCompleted");
			var grid = new Grid();
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
			grid.Children.Add(new TextBlock { Text = "header" });
			Grid.SetRow(Browser, 1);
			grid.Children.Add(Browser);
			Window = new Window { ShowActivated = false, Width = 700, Height = 500, Content = grid };
			Window.Show();
		}

		public int Loaded => Events.FindAll(e => e == "LoadCompleted").Count;

		public void Load(Action start)
		{
			int before = Loaded;
			start();
			Assert.True(GtkPump.Until(() => Loaded > before, 30000), "no LoadCompleted: " + string.Join(",", Events));
		}

		public void Dispose()
		{
			Browser.Dispose();
			Window.Close();
		}
	}

	const string ScriptPage = "<html><head><title>T1</title><script>" +
		"function add(a,b){return a+b;} function greet(n){return 'hi '+n;} function nothing(){}" +
		"function boom(){throw new Error('kaboom');} function arr(){return [1,'x',true];}" +
		"function obj(){return {a:1,b:'two'};} function half(){return 2.5;} function isNull(){return null;}" +
		"</script></head><body><input id='i' value='v0'/><div id='d'>text</div></body></html>";

	[Fact]
	public void NavigateToString_raises_the_events_in_order_and_the_page_is_scriptable() => Run(() =>
	{
		using var page = new Page();
		page.Load(() => page.Browser.NavigateToString(ScriptPage));
		Assert.Equal(new[] { "Navigating", "Navigated", "LoadCompleted" }, page.Events);
		Assert.Null(page.Browser.Source);
		var wb = page.Browser;
		Assert.Equal(7, wb.InvokeScript("add", 3, 4));
		Assert.Equal("hi bob", wb.InvokeScript("greet", "bob"));
		Assert.Equal(2.5, wb.InvokeScript("half"));
		Assert.Null(wb.InvokeScript("nothing"));
		Assert.Null(wb.InvokeScript("isNull"));
		Assert.Equal(new object?[] { 1, "x", true }, Assert.IsType<object?[]>(wb.InvokeScript("arr")));
		var map = Assert.IsType<Dictionary<string, object?>>(wb.InvokeScript("obj"));
		Assert.Equal(1, map["a"]);
		Assert.Equal("two", map["b"]);
		var missing = Assert.Throws<COMException>(() => wb.InvokeScript("doesNotExist"));
		Assert.Equal(unchecked((int)0x80020006), missing.ErrorCode);
		var thrown = Assert.Throws<COMException>(() => wb.InvokeScript("boom"));
		Assert.Contains("kaboom", thrown.Message);
	});

	[Fact]
	public void InvokeScript_works_inside_the_LoadCompleted_handler() => Run(() =>
	{
		using var page = new Page();
		object? seen = null;
		page.Browser.LoadCompleted += (s, e) => seen = page.Browser.InvokeScript("add", 1, 2);
		page.Load(() => page.Browser.NavigateToString(ScriptPage));
		Assert.Equal(3, seen);
	});

	[Fact]
	public void Document_gives_late_bound_access_to_the_page() => Run(() =>
	{
		using var page = new Page();
		Assert.Null(page.Browser.Document);
		page.Load(() => page.Browser.NavigateToString(ScriptPage));
		dynamic document = page.Browser.Document!;
		Assert.Equal("T1", (string)document.title);
		dynamic input = document.getElementById("i");
		Assert.Equal("v0", (string)input.value);
		input.value = "changed";
		Assert.Equal("changed", (string)document.getElementById("i").value);
		Assert.Equal("text", (string)document.getElementById("d").innerText);
		Assert.Contains("<input", (string)document.body.innerHTML);
		Assert.Contains("<title>T1</title>", (string)document.documentElement.outerHTML);
		Assert.Equal("T1", page.Browser.Dom.Title);
	});

	[Fact]
	public void A_file_navigation_sets_Source_and_History_and_GoBack_return() => Run(() =>
	{
		var dir = Path.Combine(RunRoot, "pages");
		Directory.CreateDirectory(dir);
		var a = Path.Combine(dir, "a.html");
		var b = Path.Combine(dir, "b.html");
		File.WriteAllText(a, "<html><title>A</title><body>a</body></html>");
		File.WriteAllText(b, "<html><title>B</title><body>b</body></html>");
		using var page = new Page();
		page.Load(() => page.Browser.Navigate(new Uri(a)));
		Assert.Equal(new Uri(a), page.Browser.Source);
		Assert.False(page.Browser.CanGoBack);
		page.Load(() => page.Browser.Navigate(new Uri(b)));
		Assert.True(GtkPump.Until(() => page.Browser.CanGoBack, 10000));
		Assert.Equal(new Uri(b), page.Browser.Source);
		page.Load(() => page.Browser.GoBack());
		Assert.Equal(new Uri(a), page.Browser.Source);
		Assert.True(GtkPump.Until(() => page.Browser.CanGoForward, 10000));
		page.Load(() => page.Browser.GoForward());
		Assert.Equal(new Uri(b), page.Browser.Source);
		page.Load(() => page.Browser.Refresh());
		Assert.Equal(new Uri(b), page.Browser.Source);
	});

	[Fact]
	public void A_cancelled_navigation_raises_only_Navigating() => Run(() =>
	{
		using var page = new Page();
		page.Load(() => page.Browser.NavigateToString(ScriptPage));
		page.Events.Clear();
		page.Browser.Navigating += (s, e) => e.Cancel = true;
		page.Browser.Navigate(new Uri("https://example.invalid/"));
		Assert.True(GtkPump.Until(() => page.Events.Count > 0, 10000));
		GtkPump.Until(() => false, 500);
		Assert.Equal(new[] { "Navigating" }, page.Events);
		Assert.Null(page.Browser.Source);
	});

	public class ScriptHost
	{
		public int Add(int a, int b) => a + b;

		public string Shout(string s) => s.ToUpperInvariant();
	}

	[Fact]
	public void window_external_calls_reach_ObjectForScripting_and_resolve_a_promise() => Run(() =>
	{
		using var page = new Page();
		page.Browser.ObjectForScripting = new ScriptHost();
		const string html = "<html><title>none</title><script>" +
			"function run(){ return window.external.Add(40, 2).then(function(v){ return window.external.Shout('r' + v); })" +
			".then(function(s){ document.title = s; }, function(e){ document.title = 'ERR ' + e.message; }); }" +
			"</script></html>";
		page.Load(() => page.Browser.NavigateToString(html));
		page.Browser.InvokeScript("run");
		Assert.True(GtkPump.Until(() => (string?)page.Browser.Dom.Title == "R42", 10000),
			"title is " + page.Browser.Dom.Title);
	});

	public class CallbackHost
	{
		public WebBrowser? Browser;

		public string Back() => "back:" + Browser!.InvokeScript("pageValue");
	}

	[Fact]
	public void A_window_external_method_may_call_InvokeScript() => Run(() =>
	{
		using var page = new Page();
		page.Browser.ObjectForScripting = new CallbackHost { Browser = page.Browser };
		const string html = "<html><title>none</title><script>" +
			"function pageValue(){ return 'v1'; }" +
			"function run(){ setTimeout(function(){ window.external.Back().then(function(s){ document.title = s; }," +
			" function(e){ document.title = 'ERR ' + e.message; }); }, 100); }" +
			"</script></html>";
		page.Load(() => page.Browser.NavigateToString(html));
		page.Browser.InvokeScript("run");
		Assert.True(GtkPump.Until(() => (string?)page.Browser.Dom.Title == "back:v1", 10000),
			"title is " + page.Browser.Dom.Title);
	});

	[Fact]
	public void Calls_made_before_the_engine_started_run_once_it_did() => Run(() =>
	{
		using var page = new Page();
		page.Browser.NavigateToString(ScriptPage);
		Assert.True(GtkPump.Until(() => page.Loaded >= 1, 30000), string.Join(",", page.Events));
		Assert.Equal(7, page.Browser.InvokeScript("add", 3, 4));
	});
}
