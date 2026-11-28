namespace System.Windows.Media.TextFormatting;

/// <summary>The axes along which <see cref="TextLine.Draw"/> inverts the line.</summary>
[Flags]
public enum InvertAxes
{
	/// <summary>No inversion.</summary>
	None = 0,
	/// <summary>Horizontal inversion.</summary>
	Horizontal = 1,
	/// <summary>Vertical inversion.</summary>
	Vertical = 2,
	/// <summary>Both axes.</summary>
	Both = Horizontal | Vertical,
}
