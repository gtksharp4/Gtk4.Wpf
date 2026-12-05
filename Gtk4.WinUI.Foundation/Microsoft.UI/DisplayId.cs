namespace Microsoft.UI;

/// <summary>Identifies a display (monitor).</summary>
public struct DisplayId
{
	public DisplayId(ulong _Value)
	{
		Value = _Value;
	}

	public ulong Value;
}
