using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
using Windows.Foundation;
using Windows.Graphics;
using WinRT.Interop;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The Edge WebView2 engine against the real runtime, inside a real (never activated) GTK window. Skipped where the
/// runtime is missing, unless GTK4_REQUIRE_WEBVIEW is set (the Windows CI script sets it), which makes it a failure.
/// </summary>
public class WebView2EdgeTests : GtkTestBase
{
	static readonly string RunRoot = Path.Combine(Path.GetTempPath(), "gtk4-wv2-tests-" + Environment.ProcessId);
	static readonly string UserData = Path.Combine(RunRoot, "profile");

	static WebView2EdgeTests()
	{
		Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER", UserData);
		AppDomain.CurrentDomain.ProcessExit += (s, e) => DeleteRunRoot();
	}

	public WebView2EdgeTests()
	{
		if (!OperatingSystem.IsWindows())
			Assert.Skip("The Edge engine runs on Windows only.");
		var availability = WebViewEngines.Probe();
		if (availability.IsAvailable)
			return;
		Assert.False(
			!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GTK4_REQUIRE_WEBVIEW")),
			availability.Reason + " (GTK4_REQUIRE_WEBVIEW is set, so this is a failure rather than a skip.)");
		Assert.Skip(availability.Reason);
	}

	[DllImport("user32.dll")]
	static extern bool EnumChildWindows(IntPtr parent, EnumProc callback, IntPtr lParam);

	[DllImport("user32.dll")]
	static extern IntPtr GetParent(IntPtr hwnd);

	[DllImport("user32.dll")]
	static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);

	[DllImport("user32.dll")]
	static extern bool IsWindowVisible(IntPtr hwnd);

	[DllImport("user32.dll")]
	static extern bool ClientToScreen(IntPtr hwnd, ref Point point);

	[DllImport("user32.dll")]
	static extern uint GetDpiForWindow(IntPtr hwnd);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	static extern int GetClassName(IntPtr hwnd, StringBuilder text, int count);

	[DllImport("user32.dll")]
	static extern IntPtr GetFocus();

	[DllImport("user32.dll")]
	static extern IntPtr SetFocus(IntPtr hwnd);

	[DllImport("user32.dll")]
	static extern IntPtr SendMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);

	delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);

	[StructLayout(LayoutKind.Sequential)]
	struct Rect
	{
		public int Left, Top, Right, Bottom;
	}

	[StructLayout(LayoutKind.Sequential)]
	struct Point
	{
		public int X, Y;
	}

	/// <summary>A window with a header row and a WebView2 below it, shown without activation.</summary>
	sealed class Harness : IDisposable
	{
		readonly WebView2EdgeTests _test;
		public readonly Microsoft.UI.Xaml.Window Window;
		public readonly WebView2 Web = new WebView2();
		public readonly List<CoreWebView2NavigationCompletedEventArgs> Completed =
			new List<CoreWebView2NavigationCompletedEventArgs>();
		public readonly List<CoreWebView2WebMessageReceivedEventArgs> Messages =
			new List<CoreWebView2WebMessageReceivedEventArgs>();

		public Harness(WebView2EdgeTests test, int width = 800, int height = 600)
		{
			_test = test;
			var grid = new Grid();
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
			Web.Margin = new Thickness(10, 0, 0, 0);
			Grid.SetRow(Web, 1);
			grid.Children.Add(new TextBlock { Text = "header" });
			grid.Children.Add(Web);
			Window = new Microsoft.UI.Xaml.Window { NoActivate = true, Content = grid };
			Window.AppWindow.Resize(new SizeInt32(width, height));
			Web.NavigationCompleted += (s, e) => Completed.Add(e);
			Web.WebMessageReceived += (s, e) => Messages.Add(e);
			Window.Activate();
			Assert.True(Pump(() => Window.Visible));
		}

		public CoreWebView2 Core => Web.CoreWebView2;

		public void Init()
		{
			var init = Web.EnsureCoreWebView2Async().AsTask();
			Assert.True(Pump(() => init.IsCompleted, 30000), "WebView2 did not initialize");
			init.GetAwaiter().GetResult();
			Assert.NotNull(Web.CoreWebView2);
		}

		public CoreWebView2NavigationCompletedEventArgs LoadHtml(string html)
		{
			int before = Completed.Count;
			Web.NavigateToString(html);
			return WaitCompleted(before + 1);
		}

		public CoreWebView2NavigationCompletedEventArgs LoadUri(Uri uri)
		{
			int before = Completed.Count;
			Web.Source = uri;
			return WaitCompleted(before + 1);
		}

		public CoreWebView2NavigationCompletedEventArgs WaitCompleted(int count)
		{
			Assert.True(Pump(() => Completed.Count >= count, 30000), "no NavigationCompleted");
			System.Diagnostics.Debug.WriteLine(Describe());
			return Completed[count - 1];
		}

		public string Describe() => string.Join("; ", Completed.ConvertAll(c => c.IsSuccess + "/" + c.HttpStatusCode + "/" + c.WebErrorStatus + "/" + c.NavigationId));

		public string Script(string js)
		{
			var task = Web.ExecuteScriptAsync(js).AsTask();
			Assert.True(Pump(() => task.IsCompleted, 20000), "script did not complete: " + js);
			return task.GetAwaiter().GetResult();
		}

		public void Dispose()
		{
			Web.Close();
			Window.Close();
		}
	}

	// Best effort: the browser processes may still hold files of the profile when the test host exits.
	static void DeleteRunRoot()
	{
		try
		{
			Directory.Delete(RunRoot, true);
		}
		catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
		{
		}
	}

	static string TempPage(string html)
	{
		var dir = Path.Combine(RunRoot, "pages", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dir);
		var file = Path.Combine(dir, "index.html");
		File.WriteAllText(file, html);
		return file;
	}

	static T Wait<T>(IAsyncOperation<T> operation)
	{
		var task = operation.AsTask();
		Assert.True(Pump(() => task.IsCompleted, 20000));
		return task.GetAwaiter().GetResult();
	}

	[Fact]
	public void NavigateToString_runs_scripts_and_ExecuteScriptAsync_returns_json()
	{
		Run(() =>
		{
			using var h = new Harness(this);
			h.Init();
			Assert.False(string.IsNullOrEmpty(h.Core.Environment.BrowserVersionString));
			var done = h.LoadHtml("<html><head><title>Hello</title></head><body><p id='p'>hi</p></body></html>");
			Assert.True(done.IsSuccess, h.Describe());
			Assert.Equal("2", h.Script("1 + 1"));
			Assert.Equal("\"hi\"", h.Script("document.getElementById('p').textContent"));
			Assert.Equal("null", h.Script("undefined"));
			Assert.Equal("{\"a\":[1,2]}", h.Script("({a:[1,2]})"));
			Assert.True(Pump(() => h.Core.DocumentTitle == "Hello"));
		});
	}

	[Fact]
	public void A_file_page_loads_through_Source_and_updates_Source_and_title()
	{
		Run(() =>
		{
			using var h = new Harness(this);
			h.Init();
			var file = TempPage("<html><head><title>FilePage</title></head><body>x</body></html>");
			var uri = new Uri(file);
			var done = h.LoadUri(uri);
			Assert.True(done.IsSuccess, h.Describe());
			Assert.Equal("\"FilePage\"", h.Script("document.title"));
			Assert.StartsWith("file:///", h.Core.Source, StringComparison.OrdinalIgnoreCase);
			Assert.True(Pump(() => h.Web.Source != null && h.Web.Source.Scheme == "file"));
		});
	}

	[Fact]
	public void Web_messages_flow_in_both_directions()
	{
		Run(() =>
		{
			using var h = new Harness(this);
			h.Init();
			h.LoadHtml(@"<html><body><script>
				window.got = [];
				window.chrome.webview.addEventListener('message', e => window.got.push(e.data));
			</script></body></html>");
			h.Script("window.chrome.webview.postMessage({a: 1, b: 'x'}); 0");
			h.Script("window.chrome.webview.postMessage('text'); 0");
			Assert.True(Pump(() => h.Messages.Count >= 2));
			Assert.Equal("{\"a\":1,\"b\":\"x\"}", h.Messages[0].WebMessageAsJson);
			Assert.Throws<ArgumentException>(() => h.Messages[0].TryGetWebMessageAsString());
			Assert.Equal("text", h.Messages[1].TryGetWebMessageAsString());
			h.Core.PostWebMessageAsJson("{\"n\":5}");
			h.Core.PostWebMessageAsString("plain");
			Assert.True(Pump(() => h.Script("window.got.length") == "2"));
			Assert.Equal("5", h.Script("window.got[0].n"));
			Assert.Equal("\"plain\"", h.Script("window.got[1]"));
		});
	}

	[Fact]
	public void A_document_created_script_runs_before_the_page_scripts_until_removed()
	{
		Run(() =>
		{
			using var h = new Harness(this);
			h.Init();
			string id = Wait(h.Core.AddScriptToExecuteOnDocumentCreatedAsync("window.injected = 'yes';"));
			Assert.False(string.IsNullOrEmpty(id));
			h.LoadHtml("<html><body><script>document.title = window.injected;</script></body></html>");
			Assert.Equal("\"yes\"", h.Script("document.title"));
			h.Core.RemoveScriptToExecuteOnDocumentCreated(id);
			h.LoadHtml("<html><body><script>document.title = String(window.injected);</script></body></html>");
			Assert.Equal("\"undefined\"", h.Script("document.title"));
		});
	}

	[Fact]
	public void Cancelling_NavigationStarting_stops_the_navigation()
	{
		Run(() =>
		{
			using var h = new Harness(this);
			h.Init();
			h.LoadHtml("<html><body>first</body></html>");
			var seen = new List<string>();
			h.Web.NavigationStarting += (s, e) =>
			{
				seen.Add(e.Uri);
				if (e.Uri.Contains("blocked"))
					e.Cancel = true;
			};
			int before = h.Completed.Count;
			h.Web.Source = new Uri(new Uri(TempPage("<html><body>second</body></html>")), "blocked.html");
			var done = h.WaitCompleted(before + 1);
			Assert.Contains(seen, u => u.Contains("blocked"));
			Assert.False(done.IsSuccess, h.Describe());
			Assert.True(CoreWebView2WebErrorStatus.OperationCanceled == done.WebErrorStatus, h.Describe());
			Assert.Equal("\"first\"", h.Script("document.body.textContent"));
		});
	}

	[Fact]
	public void History_drives_CanGoBack_and_CanGoForward()
	{
		Run(() =>
		{
			using var h = new Harness(this);
			h.Init();
			var one = new Uri(TempPage("<html><body>one</body></html>"));
			var two = new Uri(TempPage("<html><body>two</body></html>"));
			h.LoadUri(one);
			Assert.False(h.Web.CanGoBack);
			h.LoadUri(two);
			Assert.True(h.Web.CanGoBack, h.Describe());
			Assert.False(h.Web.CanGoForward);
			int before = h.Completed.Count;
			h.Web.GoBack();
			h.WaitCompleted(before + 1);
			Assert.Equal("\"one\"", h.Script("document.body.textContent"));
			Assert.True(h.Web.CanGoForward);
			Assert.False(h.Web.CanGoBack);
			before = h.Completed.Count;
			h.Web.GoForward();
			h.WaitCompleted(before + 1);
			Assert.Equal("\"two\"", h.Script("document.body.textContent"));
			before = h.Completed.Count;
			h.Web.Reload();
			h.WaitCompleted(before + 1);
		});
	}

	[Fact]
	public void A_virtual_host_maps_to_a_folder()
	{
		Run(() =>
		{
			using var h = new Harness(this);
			h.Init();
			var folder = Path.GetDirectoryName(TempPage("<html><head><title>Mapped</title></head><body>m</body></html>"))!;
			h.Core.SetVirtualHostNameToFolderMapping("app.example", folder, CoreWebView2HostResourceAccessKind.Allow);
			var done = h.LoadUri(new Uri("https://app.example/index.html"));
			Assert.True(done.IsSuccess, h.Describe());
			Assert.Equal("\"Mapped\"", h.Script("document.title"));
			Assert.Equal("\"https://app.example\"", h.Script("location.origin"));
			// The reference for the other engines: a missing file of a mapped host is not a success.
			var missing = h.LoadUri(new Uri("https://app.example/missing.html"));
			Assert.False(missing.IsSuccess, h.Describe());
			h.Core.ClearVirtualHostNameToFolderMapping("app.example");
		});
	}

	[Fact]
	public void Settings_apply_to_the_browser()
	{
		Run(() =>
		{
			using var h = new Harness(this);
			h.Init();
			h.Core.Settings.IsScriptEnabled = false;
			h.LoadHtml("<html><head><title>static</title></head><body><script>document.title='ran'</script></body></html>");
			Assert.Equal("static", h.Core.DocumentTitle);
			h.Core.Settings.IsScriptEnabled = true;
			h.Core.Settings.UserAgent = "Gtk4Test/1.0";
			h.LoadHtml("<html><body>ua</body></html>");
			Assert.Equal("\"Gtk4Test/1.0\"", h.Script("navigator.userAgent"));
		});
	}

	[DllImport("user32.dll")]
	static extern bool PrintWindow(IntPtr hwnd, IntPtr dc, uint flags);

	[DllImport("user32.dll")]
	static extern IntPtr GetDC(IntPtr hwnd);

	[DllImport("user32.dll")]
	static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);

	[DllImport("user32.dll")]
	static extern bool GetClientRect(IntPtr hwnd, out Rect rect);

	[DllImport("gdi32.dll")]
	static extern IntPtr CreateCompatibleDC(IntPtr dc);

	[DllImport("gdi32.dll")]
	static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint usage, out IntPtr bits, IntPtr section, uint offset);

	[DllImport("gdi32.dll")]
	static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

	[DllImport("gdi32.dll")]
	static extern bool DeleteObject(IntPtr obj);

	[DllImport("gdi32.dll")]
	static extern bool DeleteDC(IntPtr dc);

	[StructLayout(LayoutKind.Sequential)]
	struct BitmapInfo
	{
		public int Size, Width, Height;
		public short Planes, BitCount;
		public int Compression, SizeImage, XPels, YPels, ColorsUsed, ColorsImportant;
	}

	/// <summary>The window's own rendering (PrintWindow) as BGRA pixels, row by row, plus its size.</summary>
	static (byte[] pixels, int width, int height) Capture(IntPtr hwnd)
	{
		GetClientRect(hwnd, out var r);
		int w = r.Right - r.Left, h = r.Bottom - r.Top;
		var info = new BitmapInfo { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 };
		IntPtr screen = GetDC(hwnd);
		IntPtr dc = CreateCompatibleDC(screen);
		IntPtr bitmap = CreateDIBSection(dc, ref info, 0, out var bits, IntPtr.Zero, 0);
		IntPtr old = SelectObject(dc, bitmap);
		try
		{
			PrintWindow(hwnd, dc, 2); // PW_RENDERFULLCONTENT: includes the WebView2 child
			var pixels = new byte[w * h * 4];
			Marshal.Copy(bits, pixels, 0, pixels.Length);
			return (pixels, w, h);
		}
		finally
		{
			SelectObject(dc, old);
			DeleteObject(bitmap);
			DeleteDC(dc);
			ReleaseDC(hwnd, screen);
		}
	}

	/// <summary>The layer's host window (a child of the toplevel) that contains the browser's Chrome window.</summary>
	static IntPtr FindBrowserWindow(IntPtr hwnd)
	{
		IntPtr found = IntPtr.Zero;
		EnumChildWindows(hwnd, (c, l) =>
		{
			var name = new StringBuilder(64);
			GetClassName(c, name, 64);
			if (found == IntPtr.Zero && name.ToString().StartsWith("Chrome_WidgetWin"))
			{
				IntPtr top = c;
				while (GetParent(top) != hwnd && GetParent(top) != IntPtr.Zero)
					top = GetParent(top);
				found = top;
			}
			return true;
		}, IntPtr.Zero);
		return found;
	}

	[Fact]
	public void The_browser_window_tracks_the_element_through_resize_and_visibility()
	{
		Run(() =>
		{
			// A red header above the element and a blue column left of it: their edges, read from what GTK drew into
			// the window, must meet the browser window's edges exactly (the surface offset of client-side shadows
			// included).
			var grid = new Grid();
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
			grid.RowDefinitions.Add(new RowDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			var red = new Microsoft.UI.Xaml.Controls.Border
			{
				Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 255, 0, 0)),
			};
			Grid.SetColumnSpan(red, 2);
			var blue = new Microsoft.UI.Xaml.Controls.Border
			{
				Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 0, 0, 255)),
			};
			Grid.SetRow(blue, 1);
			var web = new WebView2
			{
				DefaultBackgroundColor = global::Windows.UI.Color.FromArgb(255, 0, 255, 0),
			};
			Grid.SetRow(web, 1);
			Grid.SetColumn(web, 1);
			grid.Children.Add(red);
			grid.Children.Add(blue);
			grid.Children.Add(web);
			var window = new Microsoft.UI.Xaml.Window { NoActivate = true, Content = grid };
			window.AppWindow.Resize(new SizeInt32(800, 600));
			try
			{
				window.Activate();
				Assert.True(Pump(() => window.Visible));
				var init = web.EnsureCoreWebView2Async().AsTask();
				Assert.True(Pump(() => init.IsCompleted, 30000));
				init.GetAwaiter().GetResult();
				IntPtr hwnd = WindowNative.GetWindowHandle(window);

				string Describe()
				{
					IntPtr child = FindBrowserWindow(hwnd);
					if (child == IntPtr.Zero)
						return "no browser window";
					GetWindowRect(child, out var cr);
					var origin = new Point();
					ClientToScreen(hwnd, ref origin);
					var (px, w, h) = Capture(hwnd);
					bool Is(int x, int y, uint argb) => x >= 0 && y >= 0 && x < w && y < h
						&& BitConverter.ToUInt32(px, (y * w + x) * 4) == argb;
					int left = cr.Left - origin.X, top = cr.Top - origin.Y;
					int midX = left + (cr.Right - cr.Left) / 2, midY = top + (cr.Bottom - cr.Top) / 2;
					int lastBlue = -1, lastRed = -1;
					for (int x = 0; x < left + 4; x++)
						if (Is(x, midY, 0xFF0000FF)) lastBlue = x;
					for (int y = 0; y < top + 4; y++)
						if (Is(midX, y, 0xFFFF0000)) lastRed = y;
					return $"child {left},{top} {cr.Right - cr.Left}x{cr.Bottom - cr.Top}; blue ends {lastBlue}; red ends {lastRed}; "
						+ $"visible {IsWindowVisible(child)}; client {w}x{h}";
				}

				bool Tracks(out string state)
				{
					state = Describe();
					var m = System.Text.RegularExpressions.Regex.Match(
						state, @"child (\d+),(\d+) (\d+)x(\d+); blue ends (-?\d+); red ends (-?\d+)");
					if (!m.Success)
						return false;
					int left = int.Parse(m.Groups[1].Value), top = int.Parse(m.Groups[2].Value);
					int width = int.Parse(m.Groups[3].Value), height = int.Parse(m.Groups[4].Value);
					int blueEnd = int.Parse(m.Groups[5].Value), redEnd = int.Parse(m.Groups[6].Value);
					return width > 100 && height > 100 && blueEnd >= 0 && redEnd >= 0
						&& Math.Abs(left - (blueEnd + 1)) <= 1 && Math.Abs(top - (redEnd + 1)) <= 1;
				}

				string last = "";
				Assert.True(Pump(() => Tracks(out last), 8000), last);
				int firstWidth = int.Parse(System.Text.RegularExpressions.Regex.Match(last, @" (\d+)x").Groups[1].Value);
// The color reaches the browser unchanged (A,R,G,B order of COREWEBVIEW2_COLOR): the blank page is green.				string pixel = "";				Assert.True(Pump(() =>				{					IntPtr host = FindBrowserWindow(hwnd);					GetWindowRect(host, out var hr);					var origin = new Point();					ClientToScreen(hwnd, ref origin);					var (px, w, h) = Capture(hwnd);					int x = (hr.Left + hr.Right) / 2 - origin.X, y = (hr.Top + hr.Bottom) / 2 - origin.Y;					if (x < 0 || y < 0 || x >= w || y >= h)						return false;					pixel = BitConverter.ToUInt32(px, (y * w + x) * 4).ToString("X8");					return pixel == "FF00FF00";				}, 8000), "background pixel " + pixel);

				window.AppWindow.Resize(new SizeInt32(1000, 700));
				Assert.True(Pump(() =>
				{
					Tracks(out last);
					var m = System.Text.RegularExpressions.Regex.Match(last, @" (\d+)x");
					return m.Success && int.Parse(m.Groups[1].Value) > firstWidth + 100;
				}, 8000), "the width did not follow the window: " + last + "; " + WindowState());

				// Seen intermittently on the hosted CI runner: the toplevel kept its first size. Say where it was.
				string WindowState()
				{
					GetWindowRect(hwnd, out var wr);
					var size = window.AppWindow.Size;
					var peer = (System.Windows.Window)typeof(Microsoft.UI.Xaml.Window)
						.GetField("_peer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
						.GetValue(window)!;
					var gtk = (Gtk.Window)peer.Widget;
					gtk.GetDefaultSize(out int dw, out int dh);
					gtk.GetSizeRequest(out int rw, out int rh);
					return $"window {wr.Left},{wr.Top}-{wr.Right},{wr.Bottom}; AppWindow {size.Width}x{size.Height}; "
						+ $"work area {System.Windows.SystemParameters.WorkArea}; peer {peer.Width}x{peer.Height}, actual "
						+ $"{peer.ActualWidth}x{peer.ActualHeight}; GTK default {dw}x{dh}, request {rw}x{rh}, allocated "
						+ $"{gtk.Width}x{gtk.Height}, maximized {gtk.IsMaximized}";
				}
				Assert.True(Pump(() => Tracks(out last), 8000), last);

				web.Visibility = Visibility.Collapsed;
				Assert.True(Pump(() => FindBrowserWindow(hwnd) is var c && (c == IntPtr.Zero || !IsWindowVisible(c)), 8000),
					"the browser stayed visible after Collapsed");
				web.Visibility = Visibility.Visible;
				Assert.True(Pump(() => Tracks(out last) && IsWindowVisible(FindBrowserWindow(hwnd)), 8000), last);
			}
			finally
			{
				web.Close();
				window.Close();
			}
		});
	}

	[Fact]
	public void The_browser_stays_inside_the_viewport_of_a_scrolled_ScrollViewer()
	{
		Run(() =>
		{
			var grid = new Grid();
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(200) });
			grid.RowDefinitions.Add(new RowDefinition());
			var header = new Microsoft.UI.Xaml.Controls.Border
			{
				Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 255, 0, 0)),
			};
			var web = new WebView2 { Height = 400 };
			var content = new StackPanel();
			content.Children.Add(new Microsoft.UI.Xaml.Controls.Border { Height = 100 });
			content.Children.Add(web);
			content.Children.Add(new Microsoft.UI.Xaml.Controls.Border { Height = 300 });
			var scroll = new ScrollViewer { Content = content };
			Grid.SetRow(scroll, 1);
			grid.Children.Add(header);
			grid.Children.Add(scroll);
			var window = new Microsoft.UI.Xaml.Window { NoActivate = true, Content = grid };
			window.AppWindow.Resize(new SizeInt32(800, 600));
			try
			{
				window.Activate();
				Assert.True(Pump(() => window.Visible));
				var init = web.EnsureCoreWebView2Async().AsTask();
				Assert.True(Pump(() => init.IsCompleted, 30000));
				init.GetAwaiter().GetResult();
				IntPtr hwnd = WindowNative.GetWindowHandle(window);
				double scale = GetDpiForWindow(hwnd) / 96.0;
				// The viewport starts where the red header ends (the window has a client-side title bar above it).
int lastRed = -1;				Assert.True(Pump(() =>				{					var (shot, shotW, shotH) = Capture(hwnd);					lastRed = -1;					for (int y = 0; y < shotH; y++)						if (BitConverter.ToUInt32(shot, (y * shotW + 60) * 4) == 0xFFFF0000)							lastRed = y;					return lastRed > 0;				}, 8000), "header not found");
				int viewTop = lastRed + 1, viewBottom = viewTop + (int)Math.Round(200 * scale);

				bool Inside(out string state)
				{
					IntPtr child = FindBrowserWindow(hwnd);
					state = "no browser window";
					if (child == IntPtr.Zero)
						return true;
					GetWindowRect(child, out var cr);
					var origin = new Point();
					ClientToScreen(hwnd, ref origin);
					int top = cr.Top - origin.Y, bottom = cr.Bottom - origin.Y;
					state = $"offset {scroll.VerticalOffset} webH {web.ActualHeight} browser {top}..{bottom} visible {IsWindowVisible(child)}, viewport {viewTop}..{viewBottom}";
					return !IsWindowVisible(child) || (top >= viewTop - 2 && bottom <= viewBottom + 2);
				}

				string last = "";
				scroll.ChangeView(null, 150, null);
				Assert.True(Pump(() => scroll.VerticalOffset > 100, 8000), "did not scroll");
				Assert.True(Pump(() =>
				{
					bool inside = Inside(out last);
					return inside && FindBrowserWindow(hwnd) != IntPtr.Zero && IsWindowVisible(FindBrowserWindow(hwnd));
				}, 8000), last);
				Pump(() => false, 500);
				Assert.True(Inside(out last), last);

				// Scrolled until the element is out of the viewport: the browser is hidden, not drawn over the header.
				scroll.ChangeView(null, scroll.ScrollableHeight, null);
				Assert.True(Pump(() => Inside(out last), 8000), last);
				Pump(() => false, 500);
				Assert.True(Inside(out last), last);
			}
			finally
			{
				web.Close();
				window.Close();
			}
		});
	}

	[Fact]
	public void A_click_on_GTK_content_takes_the_keyboard_focus_back_from_the_browser()
	{
		Run(() =>
		{
			using var h = new Harness(this);
			h.Init();
			h.LoadHtml("<html><body>f</body></html>");
			IntPtr hwnd = WindowNative.GetWindowHandle(h.Window);
			IntPtr browser = FindBrowserWindow(hwnd);
			Assert.NotEqual(IntPtr.Zero, browser);
			// Focus the browser's child window directly, then deliver the message a click on GTK content produces.
			IntPtr inner = IntPtr.Zero;
			EnumChildWindows(browser, (c, l) =>
			{
				if (inner == IntPtr.Zero)
					inner = c;
				return true;
			}, IntPtr.Zero);
			Assert.NotEqual(IntPtr.Zero, inner);
			SetFocus(inner);
			if (GetFocus() != inner)
				Assert.Skip("The test window cannot take Win32 focus without being activated.");
			SendMessage(hwnd, 0x0201, IntPtr.Zero, IntPtr.Zero);
			Assert.Equal(hwnd, GetFocus());
		});
	}

	[Fact]
	public void DefaultBackgroundColor_and_Close_are_applied_without_error()
	{
		Run(() =>
		{
			using var h = new Harness(this);
			h.Web.DefaultBackgroundColor = global::Windows.UI.Color.FromArgb(255, 10, 20, 30);
			h.Init();
			h.Web.DefaultBackgroundColor = global::Windows.UI.Color.FromArgb(0, 0, 0, 0);
			h.LoadHtml("<html><body>c</body></html>");
			h.Web.Close();
			Assert.Null(h.Web.CoreWebView2);
		});
	}
}
