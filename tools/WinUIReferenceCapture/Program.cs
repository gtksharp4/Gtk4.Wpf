using System.Diagnostics;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text.Json;
using static WinUIReferenceCapture.NativeMethods;

namespace WinUIReferenceCapture;

public static class Program
{
	const string DesktopName = "WinUIReferenceCapture";

	const string Usage = """
		WinUIReferenceCapture --exe APP.exe --out full.png [--client-out client.png] [options]
		  --args "..."       command line arguments for the app
		  --x N --y N        outer window position in pixels (default 80 80)
		  --width N --height N  outer window size in pixels (default 1000 700)
		  --step S           UI Automation action before the capture, repeatable:
							 invoke:NAME | invoke:#AutomationId | select:NAME | expand:NAME | wait:MS | dump:MAX
		  --settle-ms N      wait after sizing and after the steps before the capture (default 2500)
		  --separate-desktop  (default) run the app on its own desktop: it can never take the user's focus
		  --user-desktop-unsafe  run on the user's desktop instead; the app can steal the foreground. Only on a machine nobody works on
		  --bounds           record the UIA bounds of every element with an AutomationId (client pixels) in the evidence
		  --log FILE         JSON evidence (foreground samples, window info, steps)
		Exit codes: 0 ok, 3 no window, 4 the launched app became the foreground window (stop and switch method), 1 usage.
		""";

	public static int Main(string[] args)
	{
		var bounds = false;
		string? exe = null, appArgs = null, outFull = null, outClient = null, logPath = null;
		int x = 80, y = 80, width = 1000, height = 700, settle = 2500;
		var steps = new List<string>();
		var useDesktop = true;
		for (var i = 0; i < args.Length; i++)
		{
			string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException("Missing value for " + args[i]);
			switch (args[i])
			{
				case "--exe": exe = Next(); break;
				case "--args": appArgs = Next(); break;
				case "--out": outFull = Next(); break;
				case "--client-out": outClient = Next(); break;
				case "--log": logPath = Next(); break;
				case "--x": x = int.Parse(Next()); break;
				case "--y": y = int.Parse(Next()); break;
				case "--width": width = int.Parse(Next()); break;
				case "--height": height = int.Parse(Next()); break;
				case "--settle-ms": settle = int.Parse(Next()); break;
				case "--step": steps.Add(Next()); break;
				case "--bounds": bounds = true; break;
				case "--separate-desktop": useDesktop = true; break;
				case "--user-desktop-unsafe": useDesktop = false; break;
				default:
					Console.Error.WriteLine(Usage);
					return 1;
			}
		}

		if (exe == null || outFull == null)
		{
			Console.Error.WriteLine(Usage);
			return 1;
		}

		using var foreground = new ForegroundLog();
		var info = new Dictionary<string, object?> { ["exe"] = exe, ["steps"] = steps };
		var actions = new List<string>();
		var exit = 0;
		uint pid = 0;
		var desktopHandle = IntPtr.Zero;
		try
		{
			if (useDesktop)
			{
				var handle = desktopHandle = CreateDesktopW(DesktopName, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero);
				if (handle == IntPtr.Zero || !SetThreadDesktop(handle))
				{
					throw new System.ComponentModel.Win32Exception();
				}
			}

			pid = Launch(exe, appArgs, useDesktop ? "WinSta0\\" + DesktopName : null);
			foreground.AppPid = pid;
			foreground.Sample("after-launch");
			var hwnd = WaitForWindow(pid, TimeSpan.FromSeconds(60));
			if (hwnd == IntPtr.Zero)
			{
				Console.Error.WriteLine("no window appeared");
				exit = 3;
			}
			else
			{
				foreground.Sample("window-found");
				SetWindowPos(hwnd, HWND_BOTTOM, x, y, width, height, SWP_NOACTIVATE);
				Thread.Sleep(settle);
				foreground.Sample("after-sizing");
				foreach (var step in steps)
				{
					actions.Add(Uia.Act(hwnd, step));
					Thread.Sleep(Math.Min(settle, 1500));
				}

				if (steps.Count > 0)
				{
					Thread.Sleep(settle);
				}

				if (bounds)
				{
					var origin = new POINT();
					ClientToScreen(hwnd, ref origin);
					info["controls"] = Uia.Bounds(hwnd, origin.X, origin.Y);
				}

				foreground.Sample("before-capture");
				Capture(hwnd, outFull, outClient, info);
				foreground.Sample("after-capture");
				info["title"] = Text(hwnd);
				info["class"] = ClassName(hwnd);
				info["dpi"] = GetDpiForWindow(hwnd);
				info["scalePercent"] = GetDpiForWindow(hwnd) * 100 / 96;
			}
		}
		finally
		{
			Close(pid);
			if (desktopHandle != IntPtr.Zero)
			{
				CloseDesktop(desktopHandle);
			}

			foreground.Sample("end");
		}

		info["actions"] = actions;
		info["appTookForeground"] = foreground.AppTookForeground;
		info["foregroundChangedByOtherProcesses"] = foreground.ForegroundChangedByOthers;
		info["separateDesktop"] = useDesktop;
		info["foreground"] = foreground.Samples;
		info["exitCode"] = exit == 0 && foreground.AppTookForeground ? 4 : exit;
		if (logPath != null)
		{
			File.WriteAllText(logPath, JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true }));
		}

		Console.WriteLine($"app took foreground: {foreground.AppTookForeground}; other processes changed it: "
			+ $"{foreground.ForegroundChangedByOthers}; samples: {foreground.Samples.Count}");
		return exit == 0 && foreground.AppTookForeground ? 4 : exit;
	}

	static uint Launch(string exe, string? args, string? desktop)
	{
		var si = new STARTUPINFO { lpDesktop = desktop, dwFlags = STARTF_USESHOWWINDOW, wShowWindow = SW_SHOWNOACTIVATE };
		si.cb = System.Runtime.InteropServices.Marshal.SizeOf(si);
		var commandLine = "\"" + exe + "\"" + (args == null ? "" : " " + args);
		if (!CreateProcessW(null, commandLine, IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero,
				Path.GetDirectoryName(Path.GetFullPath(exe)), ref si, out var pi))
		{
			throw new System.ComponentModel.Win32Exception();
		}

		CloseHandle(pi.hThread);
		CloseHandle(pi.hProcess);
		return (uint)pi.dwProcessId;
	}

	static IntPtr WaitForWindow(uint pid, TimeSpan timeout)
	{
		var deadline = DateTime.UtcNow + timeout;
		while (DateTime.UtcNow < deadline)
		{
			IntPtr best = IntPtr.Zero;
			long bestArea = 0;
			EnumWindows((hwnd, _) =>
			{
				GetWindowThreadProcessId(hwnd, out var p);
				if (p != pid || !IsWindowVisible(hwnd) || Text(hwnd).Length == 0)
				{
					return true;
				}

				var cls = ClassName(hwnd);
				if (cls.Contains("IME", StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}

				GetWindowRect(hwnd, out var r);
				long area = (long)(r.Right - r.Left) * (r.Bottom - r.Top);
				if (area > bestArea)
				{
					best = hwnd;
					bestArea = area;
				}

				return true;
			}, IntPtr.Zero);
			if (best != IntPtr.Zero)
			{
				return best;
			}

			Thread.Sleep(200);
		}

		return IntPtr.Zero;
	}

	static void Capture(IntPtr hwnd, string outFull, string? outClient, Dictionary<string, object?> info)
	{
		GetWindowRect(hwnd, out var window);
		var w = window.Right - window.Left;
		var h = window.Bottom - window.Top;
		using var bitmap = new Bitmap(w, h, PixelFormat.Format32bppArgb);
		using (var g = Graphics.FromImage(bitmap))
		{
			var hdc = g.GetHdc();
			try
			{
				PrintWindow(hwnd, hdc, PW_RENDERFULLCONTENT);
			}
			finally
			{
				g.ReleaseHdc(hdc);
			}
		}

		DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out var frame, System.Runtime.InteropServices.Marshal.SizeOf<RECT>());
		var full = Rectangle.FromLTRB(frame.Left - window.Left, frame.Top - window.Top, frame.Right - window.Left,
			frame.Bottom - window.Top);
		full.Intersect(new Rectangle(0, 0, w, h));
		Save(bitmap, full, outFull);
		info["windowRect"] = new[] { window.Left, window.Top, w, h };
		info["fullSize"] = new[] { full.Width, full.Height };
		if (outClient != null)
		{
			GetClientRect(hwnd, out var client);
			var origin = new POINT();
			ClientToScreen(hwnd, ref origin);
			var rect = new Rectangle(origin.X - window.Left, origin.Y - window.Top, client.Right, client.Bottom);
			rect.Intersect(new Rectangle(0, 0, w, h));
			Save(bitmap, rect, outClient);
			info["clientSize"] = new[] { rect.Width, rect.Height };
		}
	}

	static void Save(Bitmap source, Rectangle area, string path)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
		using var cropped = source.Clone(area, PixelFormat.Format32bppArgb);
		cropped.Save(path, ImageFormat.Png);
	}

	static void Close(uint pid)
	{
		if (pid == 0)
		{
			return;
		}

		try
		{
			using var process = Process.GetProcessById((int)pid);
			process.CloseMainWindow();
			if (!process.WaitForExit(3000))
			{
				process.Kill(entireProcessTree: true);
			}
		}
		catch (ArgumentException)
		{
			// Already gone.
		}
	}
}
