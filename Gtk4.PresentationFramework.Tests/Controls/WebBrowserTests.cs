using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Controls.Web.Engines;
using System.Windows.Navigation;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>Installs a fake engine for the WebBrowser under test and restores the OS engines afterwards.</summary>
sealed class WebBrowserFakeScope : IDisposable
{
	public WebBrowserFakeScope(bool available = true, bool deferInit = false)
	{
		WebViewEngines.Factory = options =>
		{
			if (!available)
				return WebViewEngineResult.Unavailable("test: no engine");
			Engine = new FakeWebViewEngine(options);
			if (deferInit)
				Engine.InitializeGate = new TaskCompletionSource<object?>();
			return WebViewEngineResult.Available(Engine);
		};
	}

	public FakeWebViewEngine Engine { get; private set; } = null!;

	public void Dispose() => WebViewEngines.Factory = null;
}

/// <summary>
/// The logic of <see cref="WebBrowser"/> against a fake engine: navigation, event order, cancel, history, scripting.
/// No real browser and no GTK widget are needed.
/// </summary>
public class WebBrowserTests : IDisposable
{
	readonly WebBrowserFakeScope _scope = new WebBrowserFakeScope();
	readonly Action<Action> _scheduler = WebBrowser.Scheduler;
	readonly WebBrowser _wb = new WebBrowser();
	readonly List<string> _events = new List<string>();

	public WebBrowserTests()
	{
		WebBrowser.Scheduler = action => action();
		_wb.Navigating += (s, e) => _events.Add("Navigating " + e.Uri + " " + e.NavigationMode);
		_wb.Navigated += (s, e) => _events.Add("Navigated " + e.Uri);
		_wb.LoadCompleted += (s, e) => _events.Add("LoadCompleted " + e.Uri);
	}

	public void Dispose()
	{
		WebBrowser.Scheduler = _scheduler;
		_wb.Dispose();
		_scope.Dispose();
	}

	FakeWebViewEngine Engine => _scope.Engine;

	// ── Navigate ──────────────────────────────────────────────────────────────

	[Fact]
	public void Navigate_raises_Navigating_Navigated_LoadCompleted_in_order_and_sets_Source()
	{
		_wb.Navigate(new Uri("https://example.org/a"));
		Assert.Equal(new[]
		{
			"Navigating https://example.org/a New",
			"Navigated https://example.org/a",
			"LoadCompleted https://example.org/a",
		}, _events);
		Assert.Equal(new Uri("https://example.org/a"), _wb.Source);
		Assert.Contains("Navigate https://example.org/a", Engine.Calls);
	}

	[Fact]
	public void Navigate_string_parses_an_absolute_uri()
	{
		_wb.Navigate("https://example.org/s");
		Assert.Equal(new Uri("https://example.org/s"), _wb.Source);
		Assert.Throws<UriFormatException>(() => _wb.Navigate("not a uri"));
		Assert.Throws<ArgumentNullException>(() => _wb.Navigate((string)null!));
	}

	[Fact]
	public void Navigate_rejects_a_relative_uri()
	{
		var ex = Assert.Throws<ArgumentException>(() => _wb.Navigate(new Uri("a/b", UriKind.Relative)));
		Assert.Equal("source", ex.ParamName);
	}

	[Fact]
	public void Navigate_null_goes_to_about_blank_and_Source_stays_null()
	{
		_wb.Navigate((Uri?)null);
		Assert.Contains("Navigate about:blank", Engine.Calls);
		Assert.Null(_wb.Source);
		Assert.Contains("LoadCompleted ", _events);
	}

	[Fact]
	public void Setting_Source_navigates_and_setting_it_to_null_goes_to_about_blank()
	{
		_wb.Source = new Uri("https://example.org/x");
		Assert.Contains("Navigate https://example.org/x", Engine.Calls);
		_wb.Source = null;
		Assert.Contains("Navigate about:blank", Engine.Calls);
		Assert.Null(_wb.Source);
	}

	[Fact]
	public void Setting_Source_to_null_after_NavigateToString_and_to_the_current_value_navigates_again()
	{
		_wb.NavigateToString("<p/>");
		Engine.Calls.Clear();
		_wb.Source = null;
		Assert.Equal(new[] { "Navigate about:blank" }, Engine.Calls);
		_wb.Source = new Uri("https://example.org/x");
		Engine.Calls.Clear();
		_wb.Source = _wb.Source;
		Assert.Equal(new[] { "Navigate https://example.org/x" }, Engine.Calls);
	}

	[Fact]
	public void Blank_navigations_report_a_null_Uri_but_an_explicit_about_blank_keeps_it()
	{
		_wb.Navigate((Uri?)null);
		Assert.Equal(new[] { "Navigating  New", "Navigated ", "LoadCompleted " }, _events);
		_events.Clear();
		_wb.NavigateToString("<p/>");
		Assert.Equal(new[] { "Navigating  New", "Navigated ", "LoadCompleted " }, _events);
		_events.Clear();
		_wb.Navigate(new Uri("about:blank"));
		Assert.Equal("Navigating about:blank New", _events[0]);
		_events.Clear();
		_wb.Navigate(new Uri("https://example.org/n"));
		Assert.Equal("Navigating https://example.org/n New", _events[0]);
	}

	[Fact]
	public void A_throwing_Navigating_handler_cancels_the_navigation()
	{
		_wb.Navigate(new Uri("https://example.org/first"));
		_events.Clear();
		_wb.Navigating += (s, e) => throw new InvalidOperationException("handler");
		_wb.Navigate(new Uri("https://example.org/second"));
		Assert.Equal(new[] { "Navigating https://example.org/second New" }, _events);
		Assert.Equal(new Uri("https://example.org/first"), _wb.Source);
	}

	[Fact]
	public void Closing_the_owner_window_disposes_the_engine()
	{
		_wb.Navigate(new Uri("https://example.org/w"));
		var window = new System.Windows.Window();
		_wb.AttachOwner(window);
		window.Close();
		Assert.True(Engine.Disposed);
	}

	[Fact]
	public void The_extra_Navigate_arguments_are_accepted_and_ignored()
	{
		_wb.Navigate(new Uri("https://example.org/p"), "frame", new byte[] { 1 }, "X-A: b");
		Assert.Equal(new[] { "Navigate https://example.org/p" }, Engine.Calls);
	}

	[Fact]
	public void A_cancelled_navigation_raises_only_Navigating_and_leaves_Source()
	{
		_wb.Navigate(new Uri("https://example.org/first"));
		_events.Clear();
		_wb.Navigating += (s, e) => e.Cancel = true;
		_wb.Source = new Uri("https://example.org/second");
		Assert.Equal(new[] { "Navigating https://example.org/second New" }, _events);
		Assert.Equal(new Uri("https://example.org/first"), _wb.Source);
	}

	[Fact]
	public void Calls_before_the_engine_started_are_queued_in_order()
	{
		using var scope = new WebBrowserFakeScope(deferInit: true);
		using var wb = new WebBrowser();
		wb.Navigate(new Uri("https://example.org/1"));
		wb.NavigateToString("<p>2</p>");
		wb.Navigate(new Uri("https://example.org/3"));
		Assert.Empty(scope.Engine.Calls);
		Assert.Null(wb.Source);
		scope.Engine.InitializeGate!.SetResult(null);
		Assert.Equal(new[] { "Navigate https://example.org/1", "NavigateToString <p>2</p>",
			"Navigate https://example.org/3" }, scope.Engine.Calls);
		Assert.Equal(new Uri("https://example.org/3"), wb.Source);
	}

	// ── NavigateToString / NavigateToStream ───────────────────────────────────

	[Fact]
	public void NavigateToString_loads_html_and_Source_is_null()
	{
		_wb.Navigate(new Uri("https://example.org/a"));
		_wb.NavigateToString("<b>x</b>");
		Assert.Contains("NavigateToString <b>x</b>", Engine.Calls);
		Assert.Null(_wb.Source);
		Assert.Throws<ArgumentNullException>(() => _wb.NavigateToString(null!));
		Assert.Throws<ArgumentNullException>(() => _wb.NavigateToString(string.Empty));
	}

	public static IEnumerable<object[]> StreamCases()
	{
		const string text = "<p>caf\u00e9 \u20ac</p>";
		yield return new object[] { "utf8", new UTF8Encoding(false).GetBytes(text), text };
		yield return new object[] { "utf8bom", new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray(), text };
		yield return new object[] { "utf16le", Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(text)).ToArray(), text };
		yield return new object[] { "utf16be", Encoding.BigEndianUnicode.GetPreamble().Concat(Encoding.BigEndianUnicode.GetBytes(text)).ToArray(), text };
		yield return new object[] { "utf32le", new UTF32Encoding(false, true).GetPreamble().Concat(new UTF32Encoding(false, true).GetBytes(text)).ToArray(), text };
		yield return new object[] { "meta", Encoding.Latin1.GetBytes("<meta charset=\"iso-8859-1\"><p>caf\u00e9</p>"), "<meta charset=\"iso-8859-1\"><p>caf\u00e9</p>" };
	}

	[Theory]
	[MemberData(nameof(StreamCases))]
	public void NavigateToStream_detects_the_encoding(string name, byte[] bytes, string expected)
	{
		_wb.NavigateToStream(new MemoryStream(bytes));
		Assert.True(Engine.Calls.Contains("NavigateToString " + expected), name + ": " + string.Join("|", Engine.Calls));
		Assert.Null(_wb.Source);
	}

	[Fact]
	public void NavigateToStream_checks_its_argument_and_an_empty_stream_goes_to_about_blank()
	{
		Assert.Throws<ArgumentNullException>(() => _wb.NavigateToStream(null!));
		_wb.NavigateToStream(new MemoryStream());
		Assert.Contains("Navigate about:blank", Engine.Calls);
	}

	// ── History and refresh ───────────────────────────────────────────────────

	[Fact]
	public void GoBack_and_GoForward_throw_a_COMException_when_there_is_nothing_to_go_to()
	{
		Assert.False(_wb.CanGoBack);
		Assert.IsType<COMException>(Record.Exception(() => _wb.GoBack()));
		Assert.IsType<COMException>(Record.Exception(() => _wb.GoForward()));
	}

	[Fact]
	public void GoBack_and_GoForward_follow_the_engine_history_with_the_matching_NavigationMode()
	{
		_wb.Navigate(new Uri("https://example.org/a"));
		_wb.Navigate(new Uri("https://example.org/b"));
		Assert.True(_wb.CanGoBack);
		Assert.False(_wb.CanGoForward);
		_events.Clear();
		_wb.GoBack();
		Assert.Equal("Navigating https://example.org/a Back", _events[0]);
		Assert.Equal(new Uri("https://example.org/a"), _wb.Source);
		Assert.False(_wb.CanGoBack);
		Assert.True(_wb.CanGoForward);
		_events.Clear();
		_wb.GoForward();
		Assert.Equal("Navigating https://example.org/b Forward", _events[0]);
		Assert.Equal(new Uri("https://example.org/b"), _wb.Source);
	}

	[Fact]
	public void A_cancelled_GoBack_keeps_the_document()
	{
		_wb.Navigate(new Uri("https://example.org/a"));
		_wb.Navigate(new Uri("https://example.org/b"));
		_wb.Navigating += (s, e) => e.Cancel = true;
		_wb.GoBack();
		Assert.Equal(new Uri("https://example.org/b"), _wb.Source);
	}

	[Fact]
	public void Refresh_reloads_with_the_Refresh_mode_and_does_nothing_without_a_document()
	{
		_wb.Refresh();
		Assert.Null((object?)_scope.Engine);
		_wb.Navigate(new Uri("https://example.org/a"));
		_events.Clear();
		_wb.Refresh(true);
		Assert.Contains("Reload", Engine.Calls);
		Assert.Equal("Navigating https://example.org/a Refresh", _events[0]);
	}

	// ── Unavailable engine ────────────────────────────────────────────────────

	[Fact]
	public void Without_an_engine_navigation_is_a_no_op_and_scripting_reports_no_document()
	{
		using var none = new WebBrowserFakeScope(available: false);
		using var wb = new WebBrowser();
		wb.Navigate(new Uri("https://example.org/a"));
		wb.NavigateToString("<p/>");
		wb.Refresh();
		wb.Source = new Uri("https://example.org/b");
		Assert.Null(wb.Source);
		Assert.Null(wb.Document);
		Assert.Null(wb.Dom.Title);
		Assert.Throws<InvalidOperationException>(() => wb.InvokeScript("f"));
		Assert.Equal("test: no engine", wb.UnavailableReason);
	}

	// ── Dispose ───────────────────────────────────────────────────────────────

	[Fact]
	public void Dispose_disposes_the_engine_and_later_calls_throw()
	{
		_wb.Navigate(new Uri("https://example.org/a"));
		_wb.Dispose();
		Assert.True(Engine.Disposed);
		Assert.Throws<ObjectDisposedException>(() => _wb.Navigate(new Uri("https://example.org/b")));
		Assert.Throws<ObjectDisposedException>(() => _wb.InvokeScript("f"));
		_wb.Dispose();
	}
}
