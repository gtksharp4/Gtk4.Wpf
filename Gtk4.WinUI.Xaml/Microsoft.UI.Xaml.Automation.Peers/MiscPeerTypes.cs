namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>The landmark an element is, for assistive technologies that navigate by landmark.</summary>
public enum AutomationLandmarkType
{
	None = 0,
	Custom = 1,
	Form = 2,
	Main = 3,
	Navigation = 4,
	Search = 5,
}

/// <summary>The direction of a step in the automation tree.</summary>
public enum AutomationNavigationDirection
{
	Parent = 0,
	NextSibling = 1,
	PreviousSibling = 2,
	FirstChild = 3,
	LastChild = 4,
}

/// <summary>How the children of an element changed, for a structure changed event.</summary>
public enum AutomationStructureChangeType
{
	ChildAdded = 0,
	ChildRemoved = 1,
	ChildrenInvalidated = 2,
	ChildrenBulkAdded = 3,
	ChildrenBulkRemoved = 4,
	ChildrenReordered = 5,
}

/// <summary>The runtime id of a UI Automation element: two 32 bit parts.</summary>
public struct RawElementProviderRuntimeId : global::System.IEquatable<RawElementProviderRuntimeId>
{
	public uint Part1;

	public uint Part2;

	public RawElementProviderRuntimeId(uint _Part1, uint _Part2)
	{
		Part1 = _Part1;
		Part2 = _Part2;
	}

	public bool Equals(RawElementProviderRuntimeId other) => Part1 == other.Part1 && Part2 == other.Part2;

	public override bool Equals(object? obj) => obj is RawElementProviderRuntimeId other && Equals(other);

	public override int GetHashCode() => unchecked((int)Part1 * 397 ^ (int)Part2);

	public static bool operator ==(RawElementProviderRuntimeId left, RawElementProviderRuntimeId right) => left.Equals(right);

	public static bool operator !=(RawElementProviderRuntimeId left, RawElementProviderRuntimeId right) => !left.Equals(right);
}
