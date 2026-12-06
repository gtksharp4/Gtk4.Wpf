using System;

namespace Microsoft.Windows.ApplicationModel.DynamicDependency;

/// <summary>
/// The Windows App SDK bootstrapper of an unpackaged app. The layer ships the Windows App SDK surface inside the app,
/// so there is no framework package to find and load: <c>Initialize</c> and <c>TryInitialize</c> succeed (the
/// latter reporting HRESULT 0) whatever the requested version, tag, minimum version and options, and
/// <c>Shutdown</c> has nothing to release.
/// </summary>
public class Bootstrap
{
	[Flags]
	public enum InitializeOptions
	{
		None = 0,
		OnError_DebugBreak = 1,
		OnError_DebugBreak_IfDebuggerAttached = 2,
		OnError_FailFast = 4,
		OnNoMatch_ShowUI = 8,
		OnPackageIdentity_NOOP = 16,
	}

	public static void Initialize(uint majorMinorVersion)
	{
	}

	public static void Initialize(uint majorMinorVersion, string versionTag)
	{
	}

	public static void Initialize(uint majorMinorVersion, string versionTag, PackageVersion minVersion)
	{
	}

	public static void Initialize(uint majorMinorVersion, string versionTag, PackageVersion minVersion,
		InitializeOptions options)
	{
	}

	public static bool TryInitialize(uint majorMinorVersion, out int hresult)
	{
		hresult = 0;
		return true;
	}

	public static bool TryInitialize(uint majorMinorVersion, string versionTag, out int hresult)
	{
		hresult = 0;
		return true;
	}

	public static bool TryInitialize(uint majorMinorVersion, string versionTag, PackageVersion minVersion,
		out int hresult)
	{
		hresult = 0;
		return true;
	}

	public static bool TryInitialize(uint majorMinorVersion, string versionTag, PackageVersion minVersion,
		InitializeOptions options, out int hresult)
	{
		hresult = 0;
		return true;
	}

	public static void Shutdown()
	{
	}
}
