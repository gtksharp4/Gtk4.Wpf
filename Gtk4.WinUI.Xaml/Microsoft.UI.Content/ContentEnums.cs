namespace Microsoft.UI.Content;

/// <summary>The direction content is laid out in.</summary>
public enum ContentLayoutDirection
{
	LeftToRight = 0,
	RightToLeft = 1,
}

/// <summary>How a coordinate converter rounds a result to whole screen pixels.</summary>
public enum ContentCoordinateRoundingMode
{
	Auto = 0,
	Floor = 1,
	Round = 2,
	Ceiling = 3,
}
