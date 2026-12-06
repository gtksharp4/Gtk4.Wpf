namespace Microsoft.Windows.ApplicationModel.WindowsAppRuntime;

/// <summary>A Windows App SDK release number.</summary>
public struct WindowsAppRuntimeVersion
{
	public WindowsAppRuntimeVersion(uint _Major, uint _Minor, uint _Patch)
	{
		Major = _Major;
		Minor = _Minor;
		Patch = _Patch;
	}

	public uint Major;

	public uint Minor;

	public uint Patch;
}
