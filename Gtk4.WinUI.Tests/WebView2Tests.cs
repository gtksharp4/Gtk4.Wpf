using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class WebView2Tests : GtkTestBase
{
	/// <summary>Installs a fake engine factory for the test and restores the OS engines afterwards.</summary>
	sealed class FakeScope : IDisposable
	{
		public FakeScope(bool available = true, bool deferInit = false)
		{
			WebViewEngines.Factory = options =>
			{
				if (!available)
					return WebViewEngineResult.Unavailable("test: no engine");
				Engine = new FakeWebViewEngine(options);
				if (deferInit)
					Engine.InitializeGate = new TaskCompletionSource<object?>();
				Created++;
				return WebViewEngineResult.Available(Engine);
			};
			WebViewEngines.ProbeOverride = () => available
				? new WebViewEngineAvailability(true, string.Empty, "1.2.3.4")
				: new WebViewEngineAvailability(false, "test: no engine", string.Empty);
		}

		public FakeWebViewEngine Engine { get; private set; } = null!;

		public int Created { get; private set; }

		public void Dispose()
		{
			WebViewEngines.Factory = null;
			WebViewEngines.ProbeOverride = null;
		}
	}

	static async Task<T> Await<T>(Task<T> task) => await task;

	[Fact]
	public void A_new_element_has_no_browser_and_the_real_defaults()
	{
		Run(() =>
		{
			var web = new WebView2();
			Assert.Null(web.CoreWebView2);
			Assert.Null(web.Source);
			Assert.False(web.CanGoBack);
			Assert.False(web.CanGoForward);
			Assert.Equal(global::Windows.UI.Color.FromArgb(255, 255, 255, 255), web.DefaultBackgroundColor);
		});
	}

	[Fact]
	public void Setting_Source_initializes_the_browser_once_and_navigates()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			int initialized = 0;
			Exception? failure = null;
			web.CoreWebView2Initialized += (s, e) =>
			{
				initialized++;
				failure = e.Exception;
			};
			web.Source = new Uri("https://example.org/a");
			Assert.NotNull(web.CoreWebView2);
			Assert.Equal(1, scope.Created);
			Assert.Equal(1, initialized);
			Assert.Null(failure);
			Assert.Contains("Navigate https://example.org/a", scope.Engine.Calls);
			Assert.Equal("https://example.org/a", web.CoreWebView2.Source);
			web.Source = new Uri("https://example.org/b");
			Assert.Equal(1, scope.Created);
			Assert.Contains("Navigate https://example.org/b", scope.Engine.Calls);
		});
	}

	[Fact]
	public void EnsureCoreWebView2Async_is_idempotent()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			int initialized = 0;
			web.CoreWebView2Initialized += (s, e) => initialized++;
			var first = web.EnsureCoreWebView2Async().AsTask();
			var second = web.EnsureCoreWebView2Async().AsTask();
			Assert.True(Pump(() => first.IsCompleted && second.IsCompleted));
			Assert.Null(first.Exception);
			Assert.Equal(1, scope.Created);
			Assert.Equal(1, initialized);
			Assert.Same(web.CoreWebView2, web.CoreWebView2);
			Assert.Same(web.CoreWebView2.Environment, web.CoreWebView2.Environment);
			Assert.Equal(1, scope.Created);
		});
	}

	[Fact]
	public void The_environment_and_controller_options_reach_the_engine()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var options = new CoreWebView2EnvironmentOptions { AdditionalBrowserArguments = "--x", Language = "it" };
			var env = CoreWebView2Environment.CreateWithOptionsAsync("exe", "data", options).AsTask();
			Assert.True(Pump(() => env.IsCompleted));
			Assert.Equal("1.2.3.4", env.Result.BrowserVersionString);
			var controller = env.Result.CreateCoreWebView2ControllerOptions();
			controller.IsInPrivateModeEnabled = true;
			controller.ProfileName = "p";
			controller.DefaultBackgroundColor = global::Windows.UI.Color.FromArgb(1, 2, 3, 4);
			var web = new WebView2();
			var task = web.EnsureCoreWebView2Async(env.Result, controller).AsTask();
			Assert.True(Pump(() => task.IsCompleted));
			var seen = scope.Engine.Options;
			Assert.Equal("exe", seen.BrowserExecutableFolder);
			Assert.Equal("data", seen.UserDataFolder);
			Assert.Equal("--x", seen.AdditionalBrowserArguments);
			Assert.Equal("it", seen.Language);
			Assert.True(seen.IsInPrivateModeEnabled);
			Assert.Equal("p", seen.ProfileName);
			Assert.Equal(0x01020304u, seen.DefaultBackgroundColor);
			Assert.Same(env.Result, web.CoreWebView2.Environment);
		});
	}

	[Fact]
	public void NavigationStarting_can_cancel_and_NavigationCompleted_reports_the_result()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			var started = new System.Collections.Generic.List<string>();
			var completed = new System.Collections.Generic.List<CoreWebView2NavigationCompletedEventArgs>();
			web.NavigationStarting += (s, e) =>
			{
				Assert.Same(web, s);
				started.Add(e.Uri);
				e.Cancel = e.Uri.Contains("blocked");
			};
			web.NavigationCompleted += (s, e) => completed.Add(e);
			web.Source = new Uri("https://example.org/ok");
			Assert.Single(completed);
			Assert.True(completed[0].IsSuccess);
			Assert.Equal(200, completed[0].HttpStatusCode);
			Assert.Equal(CoreWebView2WebErrorStatus.Unknown, completed[0].WebErrorStatus);
			web.Source = new Uri("https://example.org/blocked");
			Assert.Equal(2, started.Count);
			Assert.Equal(2, completed.Count);
			Assert.False(completed[1].IsSuccess);
			Assert.Equal(CoreWebView2WebErrorStatus.OperationCanceled, completed[1].WebErrorStatus);
			Assert.Equal("https://example.org/ok", web.CoreWebView2.Source);
			scope.Engine.AutoComplete = false;
			web.CoreWebView2.Navigate("https://example.org/fail");
			scope.Engine.Complete(false, 404, (int)CoreWebView2WebErrorStatus.HostNameNotResolved);
			Assert.False(completed[2].IsSuccess);
			Assert.Equal(404, completed[2].HttpStatusCode);
			Assert.Equal(CoreWebView2WebErrorStatus.HostNameNotResolved, completed[2].WebErrorStatus);
		});
	}

	[Fact]
	public void The_core_events_follow_the_engine()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			Assert.True(Pump(() => web.EnsureCoreWebView2Async().AsTask().IsCompleted));
			var core = web.CoreWebView2;
			var log = new System.Collections.Generic.List<string>();
			core.ContentLoading += (s, e) => log.Add("loading");
			core.DOMContentLoaded += (s, e) => log.Add("dom");
			core.NavigationCompleted += (s, e) => log.Add("completed");
			core.SourceChanged += (s, e) => log.Add("source " + e.IsNewDocument);
			core.HistoryChanged += (s, e) => log.Add("history");
			core.DocumentTitleChanged += (s, e) => log.Add("title " + core.DocumentTitle);
			core.ProcessFailed += (s, e) => log.Add("failed " + e.ProcessFailedKind + " " + e.Reason + " " + e.ExitCode);
			core.Navigate("https://example.org/");
			scope.Engine.RaiseTitle("Hello");
			scope.Engine.RaiseProcessFailed(new WebViewProcessFailedArgs(1, 3, 7, "render"));
			Assert.Equal(new[]
			{
				"source True", "history", "loading", "dom", "completed", "title Hello",
				"failed RenderProcessExited Crashed 7",
			}, log);
			Assert.Equal("Hello", core.DocumentTitle);
		});
	}

	[Fact]
	public void NavigateToString_initializes_and_loads_the_html()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			web.NavigateToString("<p>hi</p>");
			Assert.NotNull(web.CoreWebView2);
			Assert.Contains("NavigateToString <p>hi</p>", scope.Engine.Calls);
			web.CoreWebView2.NavigateToString("<b>x</b>");
			Assert.Contains("NavigateToString <b>x</b>", scope.Engine.Calls);
		});
	}

	[Fact]
	public void Calls_queued_before_initialization_run_in_order_after_it()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			web.CoreWebView2Initialized += (s, e) => web.NavigateToString("<i>late</i>");
			web.Source = new Uri("https://example.org/first");
			Assert.Equal(new[] { "Navigate https://example.org/first", "NavigateToString <i>late</i>" },
				scope.Engine.Calls);
		});
	}

	[Fact]
	public void ExecuteScriptAsync_returns_the_json_result_and_needs_an_initialized_browser()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			Assert.Throws<InvalidOperationException>(() => web.ExecuteScriptAsync("1+1"));
			Assert.True(Pump(() => web.EnsureCoreWebView2Async().AsTask().IsCompleted));
			scope.Engine.ScriptResult = js => js == "1+1" ? "2" : "null";
			var two = web.ExecuteScriptAsync("1+1").AsTask();
			var none = web.CoreWebView2.ExecuteScriptAsync("undefined").AsTask();
			Assert.True(Pump(() => two.IsCompleted && none.IsCompleted));
			Assert.Equal("2", two.Result);
			Assert.Equal("null", none.Result);
			Assert.Equal(new[] { "1+1", "undefined" }, scope.Engine.Scripts);
		});
	}

	[Fact]
	public void Web_messages_flow_both_ways()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			Assert.True(Pump(() => web.EnsureCoreWebView2Async().AsTask().IsCompleted));
			var received = new System.Collections.Generic.List<CoreWebView2WebMessageReceivedEventArgs>();
			web.WebMessageReceived += (s, e) => received.Add(e);
			scope.Engine.RaiseMessage("https://example.org/", "\"hello\"", "hello");
			scope.Engine.RaiseMessage("https://example.org/", "{\"a\":1}", null);
			Assert.Equal(2, received.Count);
			Assert.Equal("https://example.org/", received[0].Source);
			Assert.Equal("\"hello\"", received[0].WebMessageAsJson);
			Assert.Equal("hello", received[0].TryGetWebMessageAsString());
			Assert.Equal("{\"a\":1}", received[1].WebMessageAsJson);
			Assert.Throws<ArgumentException>(() => received[1].TryGetWebMessageAsString());
			Assert.Empty(received[0].AdditionalObjects);

			web.CoreWebView2.PostWebMessageAsJson("{\"b\":2}");
			web.CoreWebView2.PostWebMessageAsString("text");
			Assert.Equal(new[] { "json:{\"b\":2}", "string:text" }, scope.Engine.Posted);

			web.CoreWebView2.Settings.IsWebMessageEnabled = false;
			scope.Engine.RaiseMessage("https://example.org/", "1", null);
			Assert.Equal(2, received.Count);
		});
	}

	[Fact]
	public void Document_created_scripts_are_added_and_removed()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			Assert.True(Pump(() => web.EnsureCoreWebView2Async().AsTask().IsCompleted));
			var id = web.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync("window.x=1").AsTask();
			Assert.True(Pump(() => id.IsCompleted));
			Assert.Equal("window.x=1", scope.Engine.AddedScripts[id.Result]);
			web.CoreWebView2.RemoveScriptToExecuteOnDocumentCreated(id.Result);
			Assert.Empty(scope.Engine.AddedScripts);
		});
	}

	[Fact]
	public void History_properties_follow_the_engine()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			web.Source = new Uri("https://example.org/1");
			Assert.False(web.CanGoBack);
			web.Source = new Uri("https://example.org/2");
			Assert.True(web.CanGoBack);
			Assert.False(web.CanGoForward);
			Assert.True(web.CoreWebView2.CanGoBack);
			web.GoBack();
			Assert.False(web.CanGoBack);
			Assert.True(web.CanGoForward);
			Assert.Equal(new Uri("https://example.org/1"), web.Source);
			web.GoForward();
			Assert.Equal(new Uri("https://example.org/2"), web.Source);
			Assert.True(web.CanGoBack);
			web.Reload();
			web.CoreWebView2.Stop();
			Assert.Contains("Reload", scope.Engine.Calls);
			Assert.Contains("Stop", scope.Engine.Calls);
			Assert.Equal(2, scope.Engine.Calls.FindAll(c => c.StartsWith("Navigate ", StringComparison.Ordinal)).Count);
		});
	}

	[Fact]
	public void History_calls_before_initialization_do_nothing()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			web.GoBack();
			web.GoForward();
			web.Reload();
			Assert.Equal(0, scope.Created);
			Assert.Null(web.CoreWebView2);
		});
	}

	[Fact]
	public void Settings_and_the_background_color_reach_the_engine()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			Assert.True(Pump(() => web.EnsureCoreWebView2Async().AsTask().IsCompleted));
			var settings = web.CoreWebView2.Settings;
			Assert.True(settings.IsScriptEnabled);
			Assert.True(settings.AreDevToolsEnabled);
			Assert.Equal(string.Empty, settings.UserAgent);
			settings.IsScriptEnabled = false;
			settings.UserAgent = "Agent/1";
			settings.AreDefaultContextMenusEnabled = false;
			Assert.False(scope.Engine.LastSettings!.IsScriptEnabled);
			Assert.Equal("Agent/1", scope.Engine.LastSettings.UserAgent);
			Assert.False(scope.Engine.LastSettings.AreDefaultContextMenusEnabled);
			Assert.Equal(0xFFFFFFFFu, scope.Engine.BackgroundColor);
			web.DefaultBackgroundColor = global::Windows.UI.Color.FromArgb(255, 16, 32, 48);
			Assert.Equal(0xFF102030u, scope.Engine.BackgroundColor);
		});
	}

	[Fact]
	public void Virtual_host_mappings_reach_the_engine()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			Assert.True(Pump(() => web.EnsureCoreWebView2Async().AsTask().IsCompleted));
			web.CoreWebView2.SetVirtualHostNameToFolderMapping(
				"app.local", "assets", CoreWebView2HostResourceAccessKind.DenyCors);
			web.CoreWebView2.ClearVirtualHostNameToFolderMapping("app.local");
			Assert.Equal(new[] { "Map app.local assets 2", "Unmap app.local" }, scope.Engine.Calls);
		});
	}

	[Fact]
	public void Navigate_rejects_a_relative_uri()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			Assert.True(Pump(() => web.EnsureCoreWebView2Async().AsTask().IsCompleted));
			Assert.Throws<ArgumentException>(() => web.CoreWebView2.Navigate("not a uri"));
		});
	}

	[Fact]
	public void Close_disposes_the_engine_and_leaves_the_placeholder()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			web.Source = new Uri("https://example.org/1");
			web.Source = new Uri("https://example.org/2");
			var core = web.CoreWebView2;
			var host = (WebViewHostElement)web.Peer;
			Assert.Same(scope.Engine, host.Engine);
			web.Close();
			Assert.True(scope.Engine.Disposed);
			Assert.Null(web.CoreWebView2);
			Assert.Null(host.Engine);
			Assert.False(web.CanGoBack);
			Assert.Throws<ObjectDisposedException>(() => core.Navigate("https://example.org/"));
			web.Close();
			var again = web.EnsureCoreWebView2Async().AsTask();
			Assert.True(Pump(() => again.IsCompleted));
			Assert.True(again.IsFaulted);
			web.Source = new Uri("https://example.org/3");
			Assert.Equal(1, scope.Created);
		});
	}

	[Fact]
	public void The_engine_widget_is_hosted_in_the_element()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			var placeholder = ((WebViewHostElement)web.Peer).Widget;
			Assert.NotNull(placeholder);
			web.Source = new Uri("https://example.org/");
			Assert.Same(placeholder, ((WebViewHostElement)web.Peer).Widget);
			Assert.Same(scope.Engine.Widget.Parent, placeholder);
			web.Close();
			Assert.Null(scope.Engine.Widget.Parent);
		});
	}

	[Fact]
	public void Without_an_engine_initialization_fails_with_the_runtime_missing_error_and_the_element_survives()
	{
		Run(() =>
		{
			using var scope = new FakeScope(available: false);
			var web = new WebView2();
			Exception? raised = null;
			int count = 0;
			web.CoreWebView2Initialized += (s, e) =>
			{
				count++;
				raised = e.Exception;
			};
			var task = web.EnsureCoreWebView2Async().AsTask();
			Assert.True(Pump(() => task.IsCompleted));
			Assert.True(task.IsFaulted);
			var com = Assert.IsType<COMException>(task.Exception!.InnerException);
			Assert.Equal(unchecked((int)0x80070002), com.HResult);
			Assert.Equal(1, count);
			Assert.Same(com, raised);
			Assert.Null(web.CoreWebView2);
			Assert.NotNull(((WebViewHostElement)web.Peer).Widget);
			// Idempotent after the failure, and a Source set later neither throws nor retries.
			var again = web.EnsureCoreWebView2Async().AsTask();
			Assert.True(again.IsFaulted);
			web.Source = new Uri("https://example.org/");
			web.NavigateToString("<p/>");
			Assert.Equal(1, count);
			Assert.Throws<InvalidOperationException>(() => web.ExecuteScriptAsync("1"));
		});
	}

	[Fact]
	public void Setting_Source_without_an_engine_does_not_throw_and_raises_the_initialized_event()
	{
		Run(() =>
		{
			using var scope = new FakeScope(available: false);
			var web = new WebView2();
			Exception? raised = null;
			web.CoreWebView2Initialized += (s, e) => raised = e.Exception;
			web.Source = new Uri("https://example.org/");
			Assert.IsType<COMException>(raised);
			Assert.Null(web.CoreWebView2);
		});
	}

	[Fact]
	public void The_default_engine_matches_its_probe()
	{
		Run(() =>
		{
			var availability = WebViewEngines.Probe();
			var result = WebViewEngines.Create(new WebViewEngineOptions());
			Assert.Equal(availability.IsAvailable, result.IsAvailable);
			if (result.IsAvailable)
				result.Engine!.Dispose();
			else
				Assert.False(string.IsNullOrEmpty(result.Reason));
		});
	}

	[Fact]
	public void A_throwing_initialized_handler_does_not_block_later_navigation()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2();
			web.CoreWebView2Initialized += (s, e) => throw new InvalidOperationException("handler");
			var task = web.EnsureCoreWebView2Async().AsTask();
			Assert.True(Pump(() => task.IsCompleted));
			Assert.NotNull(web.CoreWebView2);
			web.Source = new Uri("https://example.org/after");
			Assert.Contains("Navigate https://example.org/after", scope.Engine.Calls);
		});
	}

	[Fact]
	public void Initialization_waits_for_the_engine_and_the_widget_is_hosted_meanwhile()
	{
		Run(() =>
		{
			using var scope = new FakeScope(deferInit: true);
			var web = new WebView2();
			web.Source = new Uri("https://example.org/");
			Assert.Null(web.CoreWebView2);
			Assert.Equal(1, scope.Engine.InitializeCalls);
			Assert.Same(scope.Engine, ((WebViewHostElement)web.Peer).Engine);
			Assert.Empty(scope.Engine.Calls);
			var window = new Window { NoActivate = true, Content = web };
			window.Activate();
			scope.Engine.InitializeGate!.SetResult(null);
			Assert.True(Pump(() => web.CoreWebView2 != null));
			Assert.Contains("Navigate https://example.org/", scope.Engine.Calls);
			Assert.Contains(true, scope.Engine.HostLayouts);
			window.Close();
		});
	}

	[Fact]
	public void The_engine_widget_gets_the_arranged_size_and_none_when_collapsed()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView2 { Source = new Uri("https://example.org/") };
			var grid = new Grid { Width = 300, Height = 200 };
			grid.Children.Add(web);
			var window = new Window { NoActivate = true, Content = grid };
			window.Activate();
			var widget = scope.Engine.Widget;
			Assert.True(Pump(() => widget.Width == 300 && widget.Height == 200));
			Assert.Equal(300, web.ActualWidth);
			Assert.Equal(200, web.ActualHeight);
			web.Visibility = Visibility.Collapsed;
			Assert.True(Pump(() => scope.Engine.HostLayouts.Count > 0 && !scope.Engine.HostLayouts[^1]));
			window.Close();
		});
	}

	[Fact]
	public void The_environment_fails_like_the_real_one_when_no_runtime_exists()
	{
		Run(() =>
		{
			using var scope = new FakeScope(available: false);
			var task = CoreWebView2Environment.CreateAsync().AsTask();
			Assert.True(task.IsFaulted);
			var com = Assert.IsType<COMException>(task.Exception!.InnerException);
			Assert.Equal(unchecked((int)0x80070002), com.HResult);
			Assert.Equal(string.Empty, CoreWebView2Environment.GetAvailableBrowserVersionString());
		});
	}

	[Fact]
	public void Browser_versions_compare_numerically()
	{
		Assert.True(CoreWebView2Environment.CompareBrowserVersionString("120.0.1.0", "99.0.1.0") > 0);
		Assert.True(CoreWebView2Environment.CompareBrowserVersionString("1.2", "1.10") < 0);
		Assert.Equal(0, CoreWebView2Environment.CompareBrowserVersionString("1.2.0", "1.2"));
	}

	[Fact]
	public void The_bridge_script_delivers_messages_to_listeners()
	{
		string shim = WebViewBridge.Build("host.post(text);");
		Assert.Contains("host.post(text);", shim);
		Assert.Contains("window.chrome", shim);
		Assert.Contains("addEventListener", shim);
		Assert.Contains("removeEventListener", shim);
		Assert.Equal("window.chrome.webview.__deliver({\"a\":1});", WebViewBridge.DeliverJson("{\"a\":1}"));
		Assert.Equal("window.chrome.webview.__deliver(\"a\\\"b\\\\c\\n\\u2028\");",
			WebViewBridge.DeliverString("a\"b\\c\n\u2028"));
	}

	[Fact]
	public void WebView2_in_XAML_compiles_and_loads()
	{
		const string Code = @"
using Microsoft.UI.Xaml.Controls;
namespace GenApp
{
	public partial class Sample : Page
	{
		public Sample() { InitializeComponent(); }
	}
}";
		var type = GeneratedPage.Build(GeneratedPage.Xaml(
			"<WebView2 x:Name=\"Web\" Source=\"https://example.org/start\" DefaultBackgroundColor=\"Black\"/>"), Code);
		Run(() =>
		{
			using var scope = new FakeScope();
			var page = (Page)Activator.CreateInstance(type)!;
			var web = (WebView2)type.GetField("Web", System.Reflection.BindingFlags.NonPublic
				| System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)!.GetValue(page)!;
			Assert.Equal(new Uri("https://example.org/start"), web.Source);
			Assert.Equal(global::Windows.UI.Color.FromArgb(255, 0, 0, 0), web.DefaultBackgroundColor);
			Assert.NotNull(web.CoreWebView2);
			Assert.Contains("Navigate https://example.org/start", scope.Engine.Calls);
		});
	}
}
