using System.Runtime.InteropServices;

namespace Gtk4.WinUI.Internal;

/// <summary>The failures of the platform services this layer cannot provide.</summary>
static class PlatformErrors
{
	/// <summary>HRESULT_FROM_WIN32(ERROR_NOT_SUPPORTED).</summary>
	public const int NotSupportedHResult = unchecked((int)0x80070032);

	public const string NoPackageManager = "there is no Windows package manager";

	public const string NoPushService = "there is no Windows Push Notification Service";

	public static COMException NotSupported(string what, string reason = NoPackageManager) =>
		new COMException(what + " cannot be provided on this platform: " + reason + ".", NotSupportedHResult);
}
