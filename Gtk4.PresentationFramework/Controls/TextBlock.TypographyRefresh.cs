namespace System.Windows.Controls;

public partial class TextBlock
{
	/// <summary>Builds the label content again (for a Typography value set on the block or on one of its elements).</summary>
	internal void RefreshText() => ApplyToLabel();
}
