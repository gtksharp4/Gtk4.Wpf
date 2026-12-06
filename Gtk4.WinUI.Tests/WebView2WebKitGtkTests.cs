using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The WinUI <c>WebView2</c> on the real Linux engine (WebKitGTK 6.0). Skipped where WebKitGTK is missing, unless
/// <c>GTK4_REQUIRE_WEBVIEW=1</c> (set by the Linux CI script), which turns the skip into a failure.
/// </summary>
public class WebView2WebKitGtkTests : GtkTestBase
{
	static string? Unavailable()
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
			return "The WebKitGTK engine runs on Linux only.";
		var probe = WebViewEngines.Probe();
		return probe.IsAvailable ? null : probe.Reason;
	}

	sealed class Page : IDisposable
	{
		public Page()
		{
			Web = new WebView2();
			Window = new Window { NoActivate = true, Content = Web };
			Window.Activate();
			Assert.True(Pump(() => Web.EnsureCoreWebView2Async().AsTask().IsCompleted));
			Assert.NotNull(Web.CoreWebView2);
			Core = Web.CoreWebView2!;
		}

		public WebView2 Web { get; }

		public Window Window { get; }

		public CoreWebView2 Core { get; }

		public List<CoreWebView2NavigationCompletedEventArgs> Completed { get; } = new();

		public bool Navigate(Action start)
		{
			int before = Completed.Count;
			TypedEventHandler<CoreWebView2, CoreWebView2NavigationCompletedEventArgs> h = (s, e) => Completed.Add(e);
			Core.NavigationCompleted += h;
			start();
			bool ok = Pump(() => Completed.Count > before, 30000);
			Core.NavigationCompleted -= h;
			return ok;
		}

		public string Eval(string script)
		{
			var task = Core.ExecuteScriptAsync(script).AsTask();
			Assert.True(Pump(() => task.IsCompleted, 20000));
			return task.Result;
		}

		public void Dispose()
		{
			Web.Close();
			Window.Close();
		}
	}

	Page Open()
	{
		var reason = Unavailable();
		if (reason != null)
		{
			Assert.False(Environment.GetEnvironmentVariable("GTK4_REQUIRE_WEBVIEW") == "1" && RuntimeInformation
				.IsOSPlatform(OSPlatform.Linux), reason + " (GTK4_REQUIRE_WEBVIEW is set, so this is a failure.)");
			Assert.Skip(reason);
		}
		return new Page();
	}

	[Fact]
	public void The_probe_reports_the_installed_WebKitGTK_version()
	{
		var reason = Unavailable();
		if (reason != null)
		{
			Assert.False(Environment.GetEnvironmentVariable("GTK4_REQUIRE_WEBVIEW") == "1" && RuntimeInformation
				.IsOSPlatform(OSPlatform.Linux), reason);
			Assert.Skip(reason);
		}
		var probe = WebViewEngines.Probe();
		Assert.True(Version.TryParse(probe.BrowserVersion, out var version));
		Assert.True(version!.Major >= 2);
	}

	[Fact]
	public void NavigateToString_completes_and_ExecuteScriptAsync_returns_JSON()
	{
		Run(() =>
		{
			using var page = Open();
			Assert.True(page.Navigate(() => page.Core.NavigateToString("<html><head><title>Hello</title></head><body>x</body></html>")));
			Assert.True(page.Completed[^1].IsSuccess);
			Assert.Equal("3", page.Eval("1 + 2"));
			Assert.Equal("\"a\\\"b\"", page.Eval("'a\"b'"));
			Assert.Equal("null", page.Eval("undefined"));
			Assert.Equal("null", page.Eval("null"));
			Assert.Equal("{\"a\":[1,2]}", page.Eval("({a:[1,2]})"));
			Assert.Equal("true", page.Eval("document.body.textContent === 'x'"));
			Assert.True(Pump(() => page.Core.DocumentTitle == "Hello"));
		});
	}

	[Fact]
	public void The_element_navigates_through_Source()
	{
		Run(() =>
		{
			using var page = Open();
			string dir = Directory.CreateTempSubdirectory("wv2").FullName;
			try
			{
				File.WriteAllText(Path.Combine(dir, "a.html"), "<html><title>A</title><body>a</body></html>");
				var uri = new Uri(Path.Combine(dir, "a.html"));
				Assert.True(page.Navigate(() => page.Web.Source = uri));
				Assert.True(page.Completed[^1].IsSuccess);
				Assert.Equal("\"a\"", page.Eval("document.body.textContent"));
				Assert.Equal(uri, page.Web.Source);
			}
			finally
			{
				Directory.Delete(dir, true);
			}
		});
	}

	[Fact]
	public void NavigationStarting_can_cancel_and_completes_with_OperationCanceled()
	{
		Run(() =>
		{
			using var page = Open();
			var started = new List<string>();
			page.Core.NavigationStarting += (s, e) =>
			{
				started.Add(e.Uri);
				e.Cancel = true;
			};
			Assert.True(page.Navigate(() => page.Core.NavigateToString("<body>never</body>")));
			Assert.NotEmpty(started);
			var last = page.Completed[^1];
			Assert.False(last.IsSuccess);
			Assert.Equal(CoreWebView2WebErrorStatus.OperationCanceled, last.WebErrorStatus);
		});
	}

	[Fact]
	public void Web_messages_travel_both_ways_through_window_chrome_webview()
	{
		Run(() =>
		{
			using var page = Open();
			var received = new List<(string Json, string? Text)>();
			page.Core.WebMessageReceived += (s, e) =>
			{
				string? text = null;
				try
				{
					text = e.TryGetWebMessageAsString();
				}
				catch (Exception)
				{
				}
				received.Add((e.WebMessageAsJson, text));
			};
			const string html = "<body><script>"
				+ "window.chrome.webview.addEventListener('message', function (e) {"
				+ " document.title = typeof e.data === 'string' ? 'S:' + e.data : 'J:' + JSON.stringify(e.data); });"
				+ "window.chrome.webview.postMessage('hello');"
				+ "window.chrome.webview.postMessage({n: 1});"
				+ "</script></body>";
			Assert.True(page.Navigate(() => page.Core.NavigateToString(html)));
			Assert.True(Pump(() => received.Count == 2));
			Assert.Equal(("\"hello\"", "hello"), received[0]);
			Assert.Equal("{\"n\":1}", received[1].Json);

			page.Core.PostWebMessageAsString("back");
			Assert.True(Pump(() => page.Core.DocumentTitle == "S:back"));
			page.Core.PostWebMessageAsJson("{\"k\":2}");
			Assert.True(Pump(() => page.Core.DocumentTitle == "J:{\"k\":2}"));
		});
	}

	[Fact]
	public void Document_created_scripts_run_in_the_next_document_until_removed()
	{
		Run(() =>
		{
			using var page = Open();
			var idTask = page.Core.AddScriptToExecuteOnDocumentCreatedAsync("window.injected = 42;").AsTask();
			Assert.True(Pump(() => idTask.IsCompleted));
			Assert.True(page.Navigate(() => page.Core.NavigateToString("<body>1</body>")));
			Assert.Equal("42", page.Eval("window.injected"));
			page.Core.RemoveScriptToExecuteOnDocumentCreated(idTask.Result);
			Assert.True(page.Navigate(() => page.Core.NavigateToString("<body>2</body>")));
			Assert.Equal("\"undefined\"", page.Eval("typeof window.injected"));
		});
	}

	[Fact]
	public void The_events_arrive_in_order_and_the_virtual_host_serves_a_folder_with_history()
	{
		Run(() =>
		{
			using var page = Open();
			string dir = Directory.CreateTempSubdirectory("wv2").FullName;
			try
			{
				File.WriteAllText(Path.Combine(dir, "one.html"), "<html><title>One</title><body>one</body></html>");
				File.WriteAllText(Path.Combine(dir, "two.html"), "<html><title>Two</title><body>two</body></html>");
				page.Core.SetVirtualHostNameToFolderMapping("app.test", dir, CoreWebView2HostResourceAccessKind.Deny);
				File.WriteAllText(Path.Combine(dir, "data.json"), "{\"v\":7}");
				var order = new List<string>();
				page.Core.NavigationStarting += (s, e) => order.Add("starting " + e.Uri);
				page.Core.ContentLoading += (s, e) => order.Add("loading");
				page.Core.DOMContentLoaded += (s, e) => order.Add("dom");
				page.Core.NavigationCompleted += (s, e) => order.Add("completed");
				Assert.True(page.Navigate(() => page.Core.Navigate("https://app.test/one.html")));
				Assert.True(Pump(() => order.Contains("dom")));
				Assert.True(page.Completed[^1].IsSuccess);
				Assert.Equal(200, page.Completed[^1].HttpStatusCode);
				Assert.Equal("starting https://app.test/one.html", order[0]);
				Assert.True(order.IndexOf("loading") < order.IndexOf("completed"));
				Assert.True(order.IndexOf("dom") < order.IndexOf("completed"));
				Assert.Equal("\"one\"", page.Eval("document.body.textContent"));
				Assert.Equal("https://app.test/one.html", page.Core.Source);
				Assert.Equal("One", page.Core.DocumentTitle);
				Assert.False(page.Core.CanGoBack);

				Assert.True(page.Navigate(() => page.Core.Navigate("https://app.test/two.html")));
				Assert.Equal("\"two\"", page.Eval("document.body.textContent"));
				page.Eval("fetch('data.json').then(r => r.json()).then(j => { document.title = 'v' + j.v; })");
				Assert.True(Pump(() => page.Core.DocumentTitle == "v7", 20000));
				Assert.True(page.Core.CanGoBack);
				Assert.False(page.Core.CanGoForward);

				Assert.True(page.Navigate(() => page.Core.GoBack()));
				Assert.Equal("\"one\"", page.Eval("document.body.textContent"));
				Assert.True(page.Core.CanGoForward);

				Assert.True(page.Navigate(() => page.Core.Navigate("https://app.test/missing.html")));
				Assert.Equal(404, page.Completed[^1].HttpStatusCode);
				Assert.False(page.Completed[^1].IsSuccess);
				page.Core.ClearVirtualHostNameToFolderMapping("app.test");
			}
			finally
			{
				Directory.Delete(dir, true);
			}
		});
	}

	[Fact]
	public void Failed_load_reports_a_web_error_status()
	{
		Run(() =>
		{
			using var page = Open();
			Assert.True(page.Navigate(() => page.Core.Navigate("http://nonexistent.invalid/")));
			var last = page.Completed[^1];
			Assert.False(last.IsSuccess);
			Assert.NotEqual(CoreWebView2WebErrorStatus.Unknown, last.WebErrorStatus);
		});
	}

	[Fact]
	public void A_replaced_load_completes_as_its_own_id_and_the_new_one_succeeds()
	{
		Run(() =>
		{
			using var page = Open();
			var done = new List<CoreWebView2NavigationCompletedEventArgs>();
			var starts = new List<ulong>();
			page.Core.NavigationStarting += (s, e) => starts.Add(e.NavigationId);
			page.Core.NavigationCompleted += (s, e) => done.Add(e);
			page.Core.NavigateToString("<body>first</body>");
			page.Core.NavigateToString("<body>second</body>");
			string Describe() => "starts " + string.Join(",", starts) + "; completed " + string.Join("; ",
				done.Select(d => d.IsSuccess + "/" + d.HttpStatusCode + "/" + d.WebErrorStatus + "/" + d.NavigationId));
			Assert.True(Pump(() => done.Count >= 2 && done[^1].IsSuccess, 30000), Describe());
			Assert.True(done[^1].IsSuccess);
			Assert.Equal(done[^1].NavigationId, starts[^1]);
			Assert.NotEqual(done[0].NavigationId, done[^1].NavigationId);
		});
	}

	[Fact]
	public void Settings_disable_script_and_close_disposes_the_engine()
	{
		Run(() =>
		{
			using var page = Open();
			page.Core.Settings.IsScriptEnabled = false;
			Assert.True(page.Navigate(() => page.Core.NavigateToString("<body><script>document.title='ran'</script>x</body>")));
			Assert.NotEqual("ran", page.Core.DocumentTitle);
			Assert.Equal("2", page.Eval("1+1"));
			page.Web.Close();
			Assert.Null(page.Web.CoreWebView2);
		});
	}
}
