using System;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The real WKWebView engine through the WinUI element, in a real GTK window. macOS only (the engine and its NSView
/// exist there); GTK4_REQUIRE_WEBVIEW=1 turns "no engine" into a failure instead of a skip.
/// </summary>
public class WKWebViewEngineTests : GtkTestBase
{
	sealed class Page : IDisposable
	{
		public WebView2 Web = new WebView2();
		public Window Window = null!;

		public void Dispose() => Window?.Close();
	}

	Page Open(double width = 300, double height = 200)
	{
		Assert.SkipUnless(OperatingSystem.IsMacOS(), "WKWebView exists on macOS only.");
		var probe = WebViewEngines.Probe();
		if (!probe.IsAvailable)
		{
			Assert.False(Environment.GetEnvironmentVariable("GTK4_REQUIRE_WEBVIEW") == "1",
				"GTK4_REQUIRE_WEBVIEW is set but no engine exists: " + probe.Reason);
			Assert.Skip(probe.Reason);
		}
		var page = new Page();
		var grid = new Grid { Width = width, Height = height };
		grid.Children.Add(page.Web);
		page.Window = new Window { NoActivate = true, Content = grid };
		page.Window.Activate();
		Wait(page.Web.EnsureCoreWebView2Async().AsTask().ContinueWith(t => 0, TaskScheduler.Default));
		Assert.NotNull(page.Web.CoreWebView2);
		return page;
	}

	static T Wait<T>(Task<T> task)
	{
		Assert.True(Pump(() => task.IsCompleted, 20000), "the task did not complete");
		return task.GetAwaiter().GetResult();
	}

	static void Load(Page page, string html)
	{
		bool done = false;
		page.Web.NavigationCompleted += (s, e) => done = true;
		page.Web.NavigateToString(html);
		Assert.True(Pump(() => done, 20000), "NavigationCompleted was not raised");
	}

	[Fact]
	public void The_engine_is_available_and_reports_a_version()
	{
		Run(() =>
		{
			Assert.SkipUnless(OperatingSystem.IsMacOS(), "WKWebView exists on macOS only.");
			var probe = WebViewEngines.Probe();
			Assert.True(probe.IsAvailable, probe.Reason);
			Assert.NotEmpty(probe.BrowserVersion);
		});
	}

	[Fact]
	public void NavigateToString_completes_and_ExecuteScriptAsync_returns_json()
	{
		Run(() =>
		{
			using var page = Open();
			Load(page, "<html><head><title>T1</title></head><body>hi</body></html>");
			Assert.Equal("2", Wait(page.Web.ExecuteScriptAsync("1+1").AsTask()));
			Assert.Equal("\"abc\"", Wait(page.Web.ExecuteScriptAsync("'abc'").AsTask()));
			Assert.Equal("null", Wait(page.Web.ExecuteScriptAsync("undefined").AsTask()));
			Assert.Equal("{\"a\":[1,2]}", Wait(page.Web.ExecuteScriptAsync("({a:[1,2]})").AsTask()));
			Assert.Equal("\"T1\"", Wait(page.Web.ExecuteScriptAsync("document.title").AsTask()));
			Assert.True(Pump(() => page.Web.CoreWebView2.DocumentTitle == "T1"));
		});
	}

	[Fact]
	public void A_script_error_faults_the_task()
	{
		Run(() =>
		{
			using var page = Open();
			Load(page, "<body></body>");
			var task = page.Web.ExecuteScriptAsync("throw new Error('boom')").AsTask();
			Assert.True(Pump(() => task.IsCompleted, 20000));
			Assert.True(task.IsFaulted);
		});
	}

	[Fact]
	public void The_page_posts_messages_to_the_host_and_the_host_posts_back()
	{
		Run(() =>
		{
			using var page = Open();
			Load(page, "<body><script>window.got=[];"
				+ "chrome.webview.addEventListener('message',function(e){got.push(e.data);});</script></body>");
			string? json = null, text = null;
			page.Web.CoreWebView2.WebMessageReceived += (s, e) =>
			{
				json = e.WebMessageAsJson;
				text = e.TryGetWebMessageAsString();
			};
			Wait(page.Web.ExecuteScriptAsync("chrome.webview.postMessage({a:1})").AsTask());
			Assert.True(Pump(() => json != null));
			Assert.Equal("{\"a\":1}", json);
			json = null;
			Wait(page.Web.ExecuteScriptAsync("chrome.webview.postMessage('s')").AsTask());
			Assert.True(Pump(() => json != null));
			Assert.Equal("\"s\"", json);
			Assert.Equal("s", text);

			page.Web.CoreWebView2.PostWebMessageAsJson("{\"k\":2}");
			page.Web.CoreWebView2.PostWebMessageAsString("plain");
			Assert.True(Pump(() => Wait(page.Web.ExecuteScriptAsync("got.length").AsTask()) == "2"));
			Assert.Equal("[{\"k\":2},\"plain\"]", Wait(page.Web.ExecuteScriptAsync("got").AsTask()));
		});
	}

	[Fact]
	public void Document_created_scripts_run_in_the_next_document_and_can_be_removed()
	{
		Run(() =>
		{
			using var page = Open();
			Load(page, "<body></body>");
			var id = Wait(page.Web.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync("window.marker = 7;").AsTask());
			Load(page, "<body></body>");
			Assert.Equal("7", Wait(page.Web.ExecuteScriptAsync("window.marker").AsTask()));
			page.Web.CoreWebView2.RemoveScriptToExecuteOnDocumentCreated(id);
			Load(page, "<body></body>");
			Assert.Equal("\"undefined\"", Wait(page.Web.ExecuteScriptAsync("typeof window.marker").AsTask()));
		});
	}

	[Fact]
	public void A_canceled_navigation_completes_with_OperationCanceled()
	{
		Run(() =>
		{
			using var page = Open();
			Load(page, "<body></body>");
			CoreWebView2NavigationCompletedEventArgs? completed = null;
			page.Web.CoreWebView2.NavigationStarting += (s, e) => e.Cancel = true;
			page.Web.CoreWebView2.NavigationCompleted += (s, e) => completed = e;
			page.Web.CoreWebView2.Navigate("https://example.invalid/");
			Assert.True(Pump(() => completed != null));
			Assert.False(completed!.IsSuccess);
			Assert.Equal(CoreWebView2WebErrorStatus.OperationCanceled, completed.WebErrorStatus);
		});
	}

	[Fact]
	public void The_browser_view_takes_the_size_of_the_element()
	{
		Run(() =>
		{
			using var page = Open(300, 200);
			Load(page, "<body></body>");
			Assert.True(Pump(() => Wait(page.Web.ExecuteScriptAsync("window.innerWidth").AsTask()) == "300"));
			Assert.Equal("200", Wait(page.Web.ExecuteScriptAsync("window.innerHeight").AsTask()));
		});
	}

	[Fact]
	public void Closing_the_element_disposes_the_engine_and_the_view()
	{
		Run(() =>
		{
			using var page = Open();
			Load(page, "<body></body>");
			page.Web.Close();
			Assert.Null(page.Web.CoreWebView2);
		});
	}

	[Theory]
	[InlineData("NSURLErrorDomain", -999, 14)]
	[InlineData("NSURLErrorDomain", -1003, 13)]
	[InlineData("NSURLErrorDomain", -1009, 11)]
	[InlineData("NSURLErrorDomain", -1202, 5)]
	[InlineData("WebKitErrorDomain", 102, 14)]
	[InlineData("Other", 5, 0)]
	public void Errors_map_to_web_error_statuses(string domain, long code, int expected)
	{
		Assert.Equal(expected, WKWebViewEngine.MapError(domain, code));
	}
}
