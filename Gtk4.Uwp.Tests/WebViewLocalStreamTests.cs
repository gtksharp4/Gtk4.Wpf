using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Gtk4.WinUI.Tests;
using Windows.Foundation;
using Windows.Storage.Streams;
using Windows.UI.Xaml.Controls;
using Windows.Web;
using Xunit;

namespace Gtk4.Uwp.Tests;

/// <summary>NavigateToLocalStreamUri and AddWebAllowedObject over a fake engine.</summary>
public sealed class WebViewLocalStreamTests : GtkTestBase
{
	internal sealed class Resolver : IUriToStreamResolver
	{
		readonly Dictionary<string, string> _files;

		public Resolver(Dictionary<string, string> files) => _files = files;

		public List<string> Requested { get; } = new List<string>();

		// When set, the page at GatedPath is not given until the task completes.
		public string? GatedPath { get; set; }

		public Task? Gate { get; set; }

		public IAsyncOperation<IInputStream> UriToStreamAsync(Uri uri)
		{
			Requested.Add(uri.AbsolutePath);
			if (!_files.TryGetValue(uri.AbsolutePath, out var text))
				return Task.FromResult<IInputStream>(null!).AsAsyncOperation();
			var stream = new InMemoryRandomAccessStream();
			var bytes = Encoding.UTF8.GetBytes(text);
			var writer = stream.AsStream();
			writer.Write(bytes, 0, bytes.Length);
			writer.Flush();
			stream.Seek(0);
			if (Gate != null && uri.AbsolutePath == GatedPath)
				return Gate.ContinueWith(_ => (IInputStream)stream).AsAsyncOperation();
			return Task.FromResult<IInputStream>(stream).AsAsyncOperation();
		}
	}

	sealed class FakeScope : IDisposable
	{
		public FakeScope()
		{
			WebViewEngines.Factory = options =>
			{
				Engine = new FakeWebViewEngine(options);
				return WebViewEngineResult.Available(Engine);
			};
		}

		public FakeWebViewEngine Engine { get; private set; } = null!;

		public void Dispose() => WebViewEngines.Factory = null;
	}

	public sealed class Calculator
	{
		public int Add(int a, int b) => a + b;

		public string Greet(string who) => "hello " + who;

		public void Fail() => throw new InvalidOperationException("nope");

		public Task<int> Later() => Task.FromResult(7);
	}

	[Fact]
	public void BuildLocalStreamUri_names_the_package_and_the_hex_identifier()
	{
		var web = new WebView();
		var uri = web.BuildLocalStreamUri("abc", "/pages/one.html");
		Assert.Equal("ms-local-stream", uri.Scheme);
		Assert.EndsWith("_616263", uri.Host);
		Assert.Equal("/pages/one.html", uri.AbsolutePath);
		Assert.Equal("/x", web.BuildLocalStreamUri("abc", "x").AbsolutePath);
		Assert.Throws<ArgumentNullException>(() => web.BuildLocalStreamUri(null!, "x"));
		Assert.Throws<ArgumentNullException>(() => web.BuildLocalStreamUri("a", null!));
		Assert.Throws<ArgumentException>(() => web.BuildLocalStreamUri("", "x"));
	}

	[Fact]
	public void NavigateToLocalStreamUri_rejects_other_schemes_and_nulls()
	{
		var web = new WebView();
		var resolver = new Resolver(new Dictionary<string, string>());
		Assert.Throws<ArgumentNullException>(() => web.NavigateToLocalStreamUri(null!, resolver));
		Assert.Throws<ArgumentNullException>(() =>
			web.NavigateToLocalStreamUri(web.BuildLocalStreamUri("a", "x.html"), null!));
		Assert.Throws<ArgumentException>(() =>
			web.NavigateToLocalStreamUri(new Uri("https://example.test/x.html"), resolver));
	}

	[Fact]
	public void NavigateToLocalStreamUri_serves_the_page_and_its_relative_resources_from_a_mapped_folder()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			var resolver = new Resolver(new Dictionary<string, string>
			{
				["/site/index.html"] = "<link rel=stylesheet href=\"css/a.css\"><script src='app.js'></script>"
					+ "<img src=\"https://other.test/x.png\"><img src=\"../escape.png\">",
				["/site/css/a.css"] = "body { background: url(../img/bg.png); } @import 'b.css';",
				["/site/css/b.css"] = "p { }",
				["/site/img/bg.png"] = "png",
				["/site/app.js"] = "var x = 1;",
			});
			var completed = new List<Uri>();
			web.NavigationCompleted += (s, e) => completed.Add(e.Uri);
			var entry = web.BuildLocalStreamUri("site", "site/index.html");
			web.NavigateToLocalStreamUri(entry, resolver);
			Assert.True(Pump(() => completed.Count == 1), "The navigation did not complete.");
			var map = Assert.Single(scope.Engine.Calls, c => c.StartsWith("Map ", StringComparison.Ordinal));
			string[] parts = map.Split(' ', 4);
			string host = parts[1], folder = parts[2];
			Assert.EndsWith(".ms-local-stream.invalid", host);
			Assert.Contains($"Navigate https://{host}/site/index.html", scope.Engine.Calls);
			Assert.True(File.Exists(Path.Combine(folder, "site", "index.html")));
			Assert.True(File.Exists(Path.Combine(folder, "site", "css", "a.css")));
			Assert.True(File.Exists(Path.Combine(folder, "site", "css", "b.css")));
			Assert.True(File.Exists(Path.Combine(folder, "site", "img", "bg.png")));
			Assert.True(File.Exists(Path.Combine(folder, "site", "app.js")));
			// The external image is not asked for, and the escape stays inside the host's own paths.
			Assert.DoesNotContain(resolver.Requested, p => p.Contains("x.png"));
			// The events and Source report the ms-local-stream form.
			Assert.Equal(entry, completed[0]);
			Assert.Equal(entry, web.Source);

		});
	}

	[Fact]
	public void Two_back_to_back_navigations_navigate_once_to_the_latest_and_leave_one_folder()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			var resolver = new Resolver(new Dictionary<string, string>
			{
				["/site/one.html"] = "one",
				["/site/two.html"] = "two",
			});
			var release = new TaskCompletionSource<bool>();
			resolver.GatedPath = "/site/one.html";
			resolver.Gate = release.Task;
			var completed = new List<Uri>();
			web.NavigationCompleted += (s, e) => completed.Add(e.Uri);
			web.NavigateToLocalStreamUri(web.BuildLocalStreamUri("site", "site/one.html"), resolver);
			var latest = web.BuildLocalStreamUri("site", "site/two.html");
			web.NavigateToLocalStreamUri(latest, resolver);
			Pump(() => false, 300);
			release.SetResult(true);
			Assert.True(Pump(() => completed.Count >= 1), "The navigation did not complete.");
			Pump(() => false, 300);
			Assert.Equal(latest, Assert.Single(completed));
			Assert.Single(scope.Engine.Calls, c => c.StartsWith("Navigate ", StringComparison.Ordinal));
			Assert.EndsWith("/site/two.html", Assert.Single(scope.Engine.Calls, c => c.StartsWith("Navigate ", StringComparison.Ordinal)));
		});
	}

	[Fact]
	public void A_resolver_that_gives_no_stream_for_the_page_fails_with_NotFound()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			var failures = new List<WebErrorStatus>();
			bool completedOk = true;
			web.NavigationFailed += (s, e) => failures.Add(e.WebErrorStatus);
			web.NavigationCompleted += (s, e) => completedOk = e.IsSuccess;
			web.NavigateToLocalStreamUri(web.BuildLocalStreamUri("a", "missing.html"),
				new Resolver(new Dictionary<string, string>()));
			Assert.True(Pump(() => failures.Count == 1));
			Assert.Equal(WebErrorStatus.NotFound, failures[0]);
			Assert.False(completedOk);
			Assert.Null(scope.Engine);
		});
	}

	[Fact]
	public void An_allowed_object_gets_a_script_and_its_methods_run_on_a_message()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			web.AddWebAllowedObject("host", new Calculator());
			web.NavigateToString("x");
			Assert.True(Pump(() => scope.Engine != null && scope.Engine.Calls.Count > 0));
			Assert.Contains(scope.Engine.AddedScripts.Values, s => s.Contains("\"host\"") && s.Contains("__gtk4web"));
			scope.Engine.RaiseMessage("about:blank", "{\"__gtk4web\":\"host\",\"id\":1,\"method\":\"add\",\"args\":[2,3]}", null);
			scope.Engine.RaiseMessage("about:blank", "{\"__gtk4web\":\"host\",\"id\":2,\"method\":\"Greet\",\"args\":[\"you\"]}", null);
			scope.Engine.RaiseMessage("about:blank", "{\"__gtk4web\":\"host\",\"id\":3,\"method\":\"fail\",\"args\":[]}", null);
			scope.Engine.RaiseMessage("about:blank", "{\"__gtk4web\":\"host\",\"id\":4,\"method\":\"later\",\"args\":[]}", null);
			scope.Engine.RaiseMessage("about:blank", "{\"__gtk4web\":\"host\",\"id\":5,\"method\":\"GetType\",\"args\":[]}", null);
			Assert.True(Pump(() => scope.Engine.Posted.Count == 5));
			var replies = scope.Engine.Posted.Select(p => JsonDocument.Parse(p.Substring("json:".Length)).RootElement).ToArray();
			var byId = replies.ToDictionary(r => r.GetProperty("id").GetInt32());
			Assert.True(byId[1].GetProperty("ok").GetBoolean());
			Assert.Equal(5, byId[1].GetProperty("value").GetInt32());
			Assert.Equal("hello you", byId[2].GetProperty("value").GetString());
			Assert.False(byId[3].GetProperty("ok").GetBoolean());
			Assert.Equal("nope", byId[3].GetProperty("error").GetString());
			Assert.Equal(7, byId[4].GetProperty("value").GetInt32());
			Assert.False(byId[5].GetProperty("ok").GetBoolean());
			Assert.All(replies, r => Assert.Equal("host", r.GetProperty("__gtk4web").GetString()));
		});
	}

	[Fact]
	public void AddWebAllowedObject_validates_its_arguments_and_installs_in_a_ready_view()
	{
		Run(() =>
		{
			using var scope = new FakeScope();
			var web = new WebView();
			Assert.Throws<ArgumentNullException>(() => web.AddWebAllowedObject(null!, new object()));
			Assert.Throws<ArgumentNullException>(() => web.AddWebAllowedObject("a", null!));
			Assert.Throws<ArgumentException>(() => web.AddWebAllowedObject("not valid", new object()));
			web.NavigateToString("x");
			Assert.True(Pump(() => scope.Engine != null && scope.Engine.Calls.Count > 0));
			web.AddWebAllowedObject("late", new Calculator());
			Assert.True(Pump(() => scope.Engine.AddedScripts.Values.Any(s => s.Contains("\"late\""))));
			// A message for a name that was never added is ignored.
			scope.Engine.RaiseMessage("about:blank", "{\"__gtk4web\":\"nobody\",\"id\":1,\"method\":\"add\",\"args\":[]}", null);
			Assert.Empty(scope.Engine.Posted);
		});
	}
}
