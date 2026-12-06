namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>
/// The runtime id of a UI Automation element as two parts, what
/// <see cref="AutomationPeer.GenerateRawElementProviderRuntimeId"/> returns.
/// </summary>
public struct RawElementProviderRuntimeId
{
	public uint Part1;

	public uint Part2;

	public RawElementProviderRuntimeId(uint _Part1, uint _Part2)
	{
		Part1 = _Part1;
		Part2 = _Part2;
	}
}
