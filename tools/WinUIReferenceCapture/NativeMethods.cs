using System.Runtime.InteropServices;

namespace WinUIReferenceCapture;

static class NativeMethods
{
	public const uint STARTF_USESHOWWINDOW = 0x1;
	public const ushort SW_SHOWNOACTIVATE = 4;
	public const uint SWP_NOZORDER = 0x4;
	public static readonly IntPtr HWND_BOTTOM = new(1);
	public const uint SWP_NOACTIVATE = 0x10;
	public const uint PW_RENDERFULLCONTENT = 0x2;
	public const uint WM_CLOSE = 0x10;
	public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

	public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

	[StructLayout(LayoutKind.Sequential)]
	public struct RECT
	{
		public int Left, Top, Right, Bottom;
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct POINT
	{
		public int X, Y;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	public struct STARTUPINFO
	{
		public int cb;
		public string? lpReserved, lpDesktop, lpTitle;
		public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute;
		public uint dwFlags;
		public ushort wShowWindow, cbReserved2;
		public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct PROCESS_INFORMATION
	{
		public IntPtr hProcess, hThread;
		public int dwProcessId, dwThreadId;
	}

	[DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
	public static extern bool CreateProcessW(string? app, string cmdLine, IntPtr pa, IntPtr ta, bool inherit,
		uint flags, IntPtr env, string? cwd, ref STARTUPINFO si, out PROCESS_INFORMATION pi);

	[DllImport("kernel32.dll")]
	public static extern bool CloseHandle(IntPtr h);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern IntPtr CreateDesktopW(string name, IntPtr device, IntPtr devmode, uint flags, uint access, IntPtr sa);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern bool SetThreadDesktop(IntPtr desktop);

	[DllImport("user32.dll")]
	public static extern bool CloseDesktop(IntPtr desktop);

	[DllImport("user32.dll")]
	public static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);

	[DllImport("user32.dll")]
	public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);

	[DllImport("user32.dll")]
	public static extern bool IsWindowVisible(IntPtr hwnd);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetWindowText(IntPtr hwnd, char[] text, int max);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetClassName(IntPtr hwnd, char[] text, int max);

	[DllImport("user32.dll")]
	public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

	[DllImport("user32.dll")]
	public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

	[DllImport("user32.dll")]
	public static extern bool GetClientRect(IntPtr hwnd, out RECT rect);

	[DllImport("user32.dll")]
	public static extern bool ClientToScreen(IntPtr hwnd, ref POINT point);

	[DllImport("user32.dll")]
	public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

	[DllImport("user32.dll")]
	public static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	public static extern uint GetDpiForWindow(IntPtr hwnd);

	[DllImport("dwmapi.dll")]
	public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT rect, int size);

	public static string Text(IntPtr hwnd)
	{
		var buffer = new char[256];
		var n = GetWindowText(hwnd, buffer, buffer.Length);
		return new string(buffer, 0, n);
	}

	public static string ClassName(IntPtr hwnd)
	{
		var buffer = new char[256];
		var n = GetClassName(hwnd, buffer, buffer.Length);
		return new string(buffer, 0, n);
	}
}
