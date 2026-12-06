namespace System.Windows.Controls;

public partial class TextBlock
{
	/// <summary>Builds the label content again (after a Typography value changed on the block or an element).</summary>
	internal void RefreshText() => ApplyToLabel();
}
