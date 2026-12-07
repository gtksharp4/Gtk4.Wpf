using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Gtk4.WinUI.Tests;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.Uwp.Tests;

/// <summary>
/// The UWP <c>WebView</c> on the real Linux engine (WebKitGTK 6.0). Skipped where WebKitGTK is missing, unless
/// <c>GTK4_REQUIRE_WEBVIEW=1</c> (set by the Linux CI script), which turns the skip into a failure. The Windows and
/// macOS engines are covered by the WinUI <c>WebView2</c> suites that share them.
/// </summary>
public sealed class WebViewEngineTests : GtkTestBase
{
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
		string? reason = null;
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
			reason = "The WebKitGTK engine runs on Linux only.";
		else
		{
			var probe = WebViewEngines.Probe();
			if (!probe.IsAvailable)
				reason = probe.Reason;
		}
		if (reason != null)
		{
			Assert.False(Environment.GetEnvironmentVariable("GTK4_REQUIRE_WEBVIEW") == "1" && RuntimeInformation
				.IsOSPlatform(OSPlatform.Linux), reason + " (GTK4_REQUIRE_WEBVIEW is set, so this is a failure.)");
			Assert.Skip(reason);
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
			Assert.True(page.Load(() => page.Web.NavigateToString("<html><head><title>Hello</title></head><body>x</body></html>")));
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
	public void InvokeScriptAsync_calls_a_page_function_and_a_script_error_faults()
	{
		Run(() =>
		{
			using var page = Open();
			Assert.True(page.Load(() => page.Web.NavigateToString(
				"<script>function add(a, b) { return Number(a) + Number(b); } var app = { name: function (n) { return 'hi ' + n; } };</script>")));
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
				System.IO.File.WriteAllText(file, "<html><body><script>window.external.notify('file page');</script></body></html>");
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
