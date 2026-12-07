using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Gtk4.WinUI.Tests;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;
using Windows.Web;
using Xunit;

namespace Gtk4.Uwp.Tests;

/// <summary>The UWP WebView over the engine seam, with a fake engine (real engines: <c>WebViewEngineTests</c>).</summary>
public sealed class WebViewTests : GtkTestBase
{
	sealed class FakeScope : IDisposable
	{
		public FakeScope(bool available = true)
		{
			WebViewEngines.Factory = options =>
			{
				if (!available)
					return WebViewEngineResult.Unavailable("test: no engine");
				Engine = new FakeWebViewEngine(options);
				return WebViewEngineResult.Available(Engine);
			};
		}

		public FakeWebViewEngine Engine { get; private set; } = null!;

		public void Dispose() => WebViewEngines.Factory = null;
	}

	static string Quote(string text) => System.Text.Json.JsonSerializer.Serialize(text);

	[Fact]
	public void A_new_view_has_the_UWP_defaults_and_no_engine()
	{
		Run(() =>
		{
			var web = new WebView();
			Assert.Null(web.Engine);
			Assert.Null(web.Source);
			Assert.False(web.CanGoBack);
			Assert.False(web.CanGoForward);
			Assert.Equal(string.Empty, web.DocumentTitle);
			Assert.Equal(WebViewExecutionMode.SameThread, web.ExecutionMode);
			Assert.Equal(global::Windows.UI.Color.FromArgb(255, 255, 255, 255), web.DefaultBackgroundColor);
			Assert.Empty(web.AllowedScriptNotifyUris);
			Assert.Equal(WebViewExecutionMode.SeparateProcess,
				new WebView(WebViewExecutionMode.SeparateProcess).ExecutionMode);
		});
	}

	[Fact]
	public void Navigate_raises_the_events_in_order_and_follows_the_source()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			var log = new List<string>();
			web.NavigationStarting += (s, e) => log.Add("starting " + e.Uri);
			web.ContentLoading += (s, e) => log.Add("loading " + e.Uri);
			web.DOMContentLoaded += (s, e) => log.Add("dom " + e.Uri);
			web.NavigationCompleted += (s, e) => log.Add($"completed {e.Uri} {e.IsSuccess} {e.WebErrorStatus}");
			web.LoadCompleted += (s, e) => log.Add("load " + e.Uri);
			web.Navigate(new Uri("https://example.test/a"));
			Assert.True(Pump(() => log.Count >= 5));
			Assert.Equal(new[]
			{
				"starting https://example.test/a",
				"loading https://example.test/a",
				"dom https://example.test/a",
				"completed https://example.test/a True Unknown",
				"load https://example.test/a",
			}, log);
			Assert.Equal(new Uri("https://example.test/a"), web.Source);
			Assert.Contains("Navigate https://example.test/a", scope.Engine.Calls);
		});
	}

	[Fact]
	public void Setting_Source_navigates_and_a_canceled_navigation_raises_nothing_more()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			int completed = 0;
			bool cancel = true;
			web.NavigationStarting += (s, e) => e.Cancel = cancel;
			web.NavigationCompleted += (s, e) => completed++;
			web.Source = new Uri("https://example.test/blocked");
			Assert.True(Pump(() => scope.Engine != null && scope.Engine.Calls.Count > 0));
			Assert.Equal(0, completed);
			cancel = false;
			web.Source = new Uri("https://example.test/ok");
			Assert.True(Pump(() => completed == 1));
		});
	}

	[Fact]
	public void Leaving_the_tree_disposes_the_engine_and_the_next_navigation_creates_another()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var window = Windows.UI.Xaml.Window.Current;
			window.NoActivate = true;
			var web = new WebView();
			window.Content = web;
			window.Activate();
			Assert.True(Pump(() => web.Peer.IsLoaded));
			bool done = false;
			web.NavigationCompleted += (s, e) => done = true;
			web.NavigateToString("<p>a</p>");
			Assert.True(Pump(() => done));
			var first = scope.Engine;
			window.Content = null!;
			Assert.True(Pump(() => first.Disposed));
			Assert.Null(web.Engine);
			done = false;
			web.NavigateToString("<p>b</p>");
			Assert.True(Pump(() => done));
			Assert.NotSame(first, scope.Engine);
			window.Close();
		});
	}

	[Fact]
	public void NavigateToString_loads_the_text()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			bool done = false;
			web.NavigationCompleted += (s, e) => done = e.IsSuccess;
			web.NavigateToString("<p>hi</p>");
			Assert.True(Pump(() => done));
			Assert.Contains("NavigateToString <p>hi</p>", scope.Engine.Calls);
			Assert.Throws<ArgumentNullException>(() => web.NavigateToString(null!));
			Assert.Throws<ArgumentNullException>(() => web.Navigate(null!));
		});
	}

	[Fact]
	public void A_failed_navigation_raises_NavigationFailed_and_NavigationCompleted_with_the_status()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			web.Navigate(new Uri("https://example.test/first"));
			Assert.True(Pump(() => scope.Engine != null));
			scope.Engine.AutoComplete = false;
			WebViewNavigationFailedEventArgs? failed = null;
			WebViewNavigationCompletedEventArgs? completed = null;
			web.NavigationFailed += (s, e) => failed = e;
			web.NavigationCompleted += (s, e) => completed = e;
			web.Navigate(new Uri("https://example.test/missing"));
			scope.Engine.Complete(false, 404, 0);
			Assert.NotNull(failed);
			Assert.Equal(WebErrorStatus.NotFound, failed!.WebErrorStatus);
			Assert.False(completed!.IsSuccess);
			Assert.Equal(WebErrorStatus.NotFound, completed.WebErrorStatus);
			scope.Engine.Complete(false, 0, 13);
			Assert.Equal(WebErrorStatus.HostNameNotResolved, failed.WebErrorStatus);
		});
	}

	[Fact]
	public void Without_an_engine_a_navigation_fails_with_an_Unknown_status()
	{
		Run(() =>
		{
			using var scope = new FakeScope(false);
			var web = new WebView();
			WebViewNavigationFailedEventArgs? failed = null;
			web.NavigationFailed += (s, e) => failed = e;
			web.Navigate(new Uri("https://example.test/"));
			Assert.True(Pump(() => failed != null));
			Assert.Equal(WebErrorStatus.Unknown, failed!.WebErrorStatus);
			Assert.Equal(new Uri("https://example.test/"), failed.Uri);
			// A later navigation fails at once.
			failed = null;
			web.Navigate(new Uri("https://example.test/again"));
			Assert.NotNull(failed);
		});
	}

	[Fact]
	public void History_and_title_follow_the_engine_and_GoBack_Refresh_Stop_reach_it()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			web.Navigate(new Uri("https://example.test/1"));
			Assert.True(Pump(() => scope.Engine != null));
			web.Navigate(new Uri("https://example.test/2"));
			Assert.True(web.CanGoBack);
			Assert.False(web.CanGoForward);
			web.GoBack();
			Assert.Equal(new Uri("https://example.test/1"), web.Source);
			Assert.True(web.CanGoForward);
			web.GoForward();
			web.Refresh();
			web.Stop();
			Assert.Contains("Reload", scope.Engine.Calls);
			Assert.Contains("Stop", scope.Engine.Calls);
			scope.Engine.RaiseTitle("Page two");
			Assert.Equal("Page two", web.DocumentTitle);
		});
	}

	[Fact]
	public void DefaultBackgroundColor_reaches_the_engine_before_and_after_it_exists()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView { DefaultBackgroundColor = global::Windows.UI.Color.FromArgb(255, 1, 2, 3) };
			web.NavigateToString("x");
			Assert.True(Pump(() => scope.Engine?.BackgroundColor != null));
			Assert.Equal(0xFF010203u, scope.Engine.BackgroundColor);
			web.DefaultBackgroundColor = global::Windows.UI.Color.FromArgb(255, 9, 8, 7);
			Assert.Equal(0xFF090807u, scope.Engine.BackgroundColor);
		});
	}

	[Fact]
	public void InvokeScriptAsync_calls_the_named_function_and_returns_a_string()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			web.NavigateToString("x");
			Assert.True(Pump(() => scope.Engine != null));
			scope.Engine.ScriptResult = script => Quote("Rresult");
			var task = web.InvokeScriptAsync("app.update", new[] { "a\"b", "c" }).AsTask();
			Assert.True(Pump(() => task.IsCompleted));
			Assert.Equal("result", task.Result);
			string sent = scope.Engine.Scripts.Last();
			Assert.Contains("\"app.update\"", sent);
			Assert.Contains("[\"a\\\"b\",\"c\"]", sent);
		});
	}

	[Fact]
	public void InvokeScriptAsync_faults_with_the_script_error()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			web.NavigateToString("x");
			Assert.True(Pump(() => scope.Engine != null));
			scope.Engine.ScriptResult = script => Quote("Eboom");
			var task = web.InvokeScriptAsync("eval", new[] { "throw 1" }).AsTask();
			Assert.True(Pump(() => task.IsCompleted));
			Assert.True(task.IsFaulted);
			Assert.Equal("boom", task.Exception!.InnerException!.Message);
		});
	}

	[Fact]
	public void The_notify_shim_is_injected_and_ScriptNotify_honors_the_allowed_uris()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			var notes = new List<(Uri? From, string Value)>();
			web.ScriptNotify += (s, e) => notes.Add((e.CallingUri, e.Value));
			web.NavigateToString("x");
			Assert.True(Pump(() => scope.Engine != null));
			Assert.Contains(scope.Engine.AddedScripts.Values, s => s.Contains("external"));
			string note = "{\"gtk4.scriptNotify\":\"hello\"}";
			// Content from string, and a web page that is not allowed.
			scope.Engine.RaiseMessage("about:blank", note, null);
			scope.Engine.RaiseMessage("https://web.test/page", note, null);
			Assert.Single(notes);
			Assert.Equal("hello", notes[0].Value);
			web.AllowedScriptNotifyUris = new List<Uri> { new Uri("https://web.test/") };
			scope.Engine.RaiseMessage("https://web.test/other", note, null);
			scope.Engine.RaiseMessage("https://elsewhere.test/", note, null);
			Assert.Equal(2, notes.Count);
			Assert.Equal(new Uri("https://web.test/other"), notes[1].From);
			web.AllowedScriptNotifyUris = WebView.AnyScriptNotifyUri;
			scope.Engine.RaiseMessage("https://elsewhere.test/", note, null);
			Assert.Equal(3, notes.Count);
			// A message that is not a notify call is ignored.
			scope.Engine.RaiseMessage("about:blank", "{\"other\":1}", null);
			Assert.Equal(3, notes.Count);
		});
	}
}
