using System;

namespace Microsoft.UI.Text;

public enum HorizontalCharacterAlignment
{
	Left = 0,
	Right = 1,
	Center = 2,
}

public enum VerticalCharacterAlignment
{
	Top = 0,
	Baseline = 1,
	Bottom = 2,
}

/// <summary>
/// How a point of a text range is asked for (<c>GetPoint</c>, <c>GetRect</c>, <c>SetPoint</c>, <c>ScrollIntoView</c>,
/// <c>GetRangeFromPoint</c>). The layer reports every point in the client coordinates of the text control (GTK 4 gives
/// no screen position), so <see cref="ClientCoordinates"/> changes nothing; <see cref="Start"/> picks the start of the
/// range, <see cref="IncludeInset"/> is ignored (the controls have no inset of their own).
/// </summary>
[Flags]
public enum PointOptions
{
	None = 0,
	IncludeInset = 1,
	Start = 32,
	ClientCoordinates = 256,
	AllowOffClient = 512,
	Transform = 1024,
	NoHorizontalScroll = 65536,
	NoVerticalScroll = 262144,
}

/// <summary>The API contract marker of Microsoft.UI.Text; it has no members.</summary>
public enum TextApiContract
{
}
