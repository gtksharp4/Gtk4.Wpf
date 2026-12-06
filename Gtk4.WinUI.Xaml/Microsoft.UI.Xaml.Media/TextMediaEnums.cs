namespace Microsoft.UI.Xaml.Media;

/// <summary>The bold and italic simulation of a <see cref="Documents.Glyphs"/> run.</summary>
public enum StyleSimulations
{
	None = 0,
	BoldSimulation = 1,
	ItalicSimulation = 2,
	BoldItalicSimulation = 3,
}

/// <summary>How an element is composited over what is behind it.</summary>
public enum ElementCompositeMode
{
	Inherit = 0,
	SourceOver = 1,
	MinBlend = 2,
}
