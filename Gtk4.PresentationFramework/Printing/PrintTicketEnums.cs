namespace System.Printing;

/// <summary>How copies are collated.</summary>
public enum Collation
{
	Unknown = 0,
	Collated = 1,
	Uncollated = 2,
}

/// <summary>Single or double sided printing.</summary>
public enum Duplexing
{
	Unknown = 0,
	OneSided = 1,
	TwoSidedLongEdge = 2,
	TwoSidedShortEdge = 3,
}

/// <summary>The colour mode.</summary>
public enum OutputColor
{
	Unknown = 0,
	Color = 1,
	Grayscale = 2,
	Monochrome = 3,
}

/// <summary>The page orientation.</summary>
public enum PageOrientation
{
	Unknown = 0,
	Landscape = 1,
	Portrait = 2,
	ReverseLandscape = 3,
	ReversePortrait = 4,
}

/// <summary>The order in which pages print.</summary>
public enum PageOrder
{
	Unknown = 0,
	Standard = 1,
	Reverse = 2,
}

/// <summary>Where the staple goes.</summary>
public enum Stapling
{
	Unknown = 0,
	None = 1,
	StapleTopLeft = 2,
	StapleTopRight = 3,
	StapleBottomLeft = 4,
	StapleBottomRight = 5,
	StapleDualLeft = 6,
	StapleDualRight = 7,
	StapleDualTop = 8,
	StapleDualBottom = 9,
	SaddleStitch = 10,
}

/// <summary>A named paper size.</summary>
public enum PageMediaSizeName
{
	Unknown = 0,
	ISOA3,
	ISOA4,
	ISOA5,
	NorthAmericaLetter,
	NorthAmericaLegal,
	NorthAmericaTabloid,
	NorthAmericaExecutive,
}

/// <summary>A named print resolution.</summary>
public enum PageQualitativeResolution
{
	Unknown = 0,
	Default = 1,
	Draft = 2,
	High = 3,
	Normal = 4,
	Other = 5,
}
