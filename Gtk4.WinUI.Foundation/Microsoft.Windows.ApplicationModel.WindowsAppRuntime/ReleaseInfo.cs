namespace Microsoft.Windows.ApplicationModel.WindowsAppRuntime;

/// <summary>The Windows App SDK release whose surface this layer implements: 2.7.0, a release without version tag.</summary>
public static class ReleaseInfo
{
	internal const ushort MajorNumber = 2;
	internal const ushort MinorNumber = 7;
	internal const ushort PatchNumber = 0;

	/// <summary>The major and minor number as the 32-bit value the bootstrapper takes: 0x00020007.</summary>
	internal static uint MajorMinor => ((uint)MajorNumber << 16) | MinorNumber;

	public static ushort Major => MajorNumber;

	public static ushort Minor => MinorNumber;

	public static ushort Patch => PatchNumber;

	public static string VersionTag => string.Empty;

	public static string AsString => MajorNumber + "." + MinorNumber + "." + PatchNumber;
}
