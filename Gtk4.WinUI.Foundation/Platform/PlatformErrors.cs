using System.Runtime.InteropServices;

namespace Gtk4.WinUI.Internal;

/// <summary>The failures of the platform services this layer cannot provide.</summary>
static class PlatformErrors
{
	/// <summary>HRESULT_FROM_WIN32(ERROR_NOT_SUPPORTED).</summary>
	public const int NotSupportedHResult = unchecked((int)0x80070032);

	public static COMException NotSupported(string what) =>
		new COMException(what + " is not supported on this platform: there is no Windows package manager.",
			NotSupportedHResult);
}
