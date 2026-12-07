using System;
using System.Runtime.InteropServices;

namespace Microsoft.UI.Windowing;

public sealed partial class OverlappedPresenter
{
	static OverlappedPresenterState? _requested;

	/// <summary>
	/// The window state the process was started with. On Windows it is the <c>wShowWindow</c> of the process startup info
	/// when the launcher gave one (a shortcut set to start maximized or minimized); on Linux and macOS there is no such
	/// state and it is <see cref="OverlappedPresenterState.Restored"/>.
	/// </summary>
	public static OverlappedPresenterState RequestedStartupState => _requested ??= StartupState.Read();
}

/// <summary>Reads the show state of the process startup info.</summary>
static class StartupState
{
	const uint UseShowWindow = 0x1;
	const ushort ShowMinimized = 2, ShowMaximized = 3, Minimize = 6, ShowMinNoActive = 7;

	internal static OverlappedPresenterState Read()
	{
		if (!OperatingSystem.IsWindows())
			return OverlappedPresenterState.Restored;
		try
		{
			var info = new Info { cb = (uint)Marshal.SizeOf<Info>() };
			GetStartupInfoW(ref info);
			return Map(info.dwFlags, info.wShowWindow);
		}
		catch (Exception)
		{
			return OverlappedPresenterState.Restored;
		}
	}

	/// <summary>The state a <c>SW_*</c> show command asks for; only used when the flags say the field is valid.</summary>
	internal static OverlappedPresenterState Map(uint flags, ushort showWindow)
	{
		if ((flags & UseShowWindow) == 0)
			return OverlappedPresenterState.Restored;
		return showWindow switch
		{
			ShowMaximized => OverlappedPresenterState.Maximized,
			ShowMinimized or Minimize or ShowMinNoActive => OverlappedPresenterState.Minimized,
			_ => OverlappedPresenterState.Restored,
		};
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	struct Info
	{
		public uint cb;
		public IntPtr lpReserved;
		public IntPtr lpDesktop;
		public IntPtr lpTitle;
		public uint dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
		public ushort wShowWindow, cbReserved2;
		public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	static extern void GetStartupInfoW(ref Info info);
}
