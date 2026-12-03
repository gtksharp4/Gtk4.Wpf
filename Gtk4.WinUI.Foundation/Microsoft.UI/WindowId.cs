namespace Microsoft.UI;

/// <summary>Identifies a top-level window.</summary>
public struct WindowId
{
	public WindowId(ulong _Value)
	{
		Value = _Value;
	}

	public ulong Value;
}
