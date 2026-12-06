using global::Windows.ApplicationModel;

namespace Microsoft.Windows.ApplicationModel.WindowsAppRuntime;

/// <summary>
/// The version of the Windows App Runtime, which on this layer is the runtime the app runs in: the 2.7.0 release
/// reports the runtime package version 2.7.0.0.
/// </summary>
public static class RuntimeInfo
{
	public static PackageVersion Version => new PackageVersion(ReleaseInfo.MajorNumber, ReleaseInfo.MinorNumber, 0, 0);

	public static string AsString => ReleaseInfo.MajorNumber + "." + ReleaseInfo.MinorNumber + ".0.0";
}
