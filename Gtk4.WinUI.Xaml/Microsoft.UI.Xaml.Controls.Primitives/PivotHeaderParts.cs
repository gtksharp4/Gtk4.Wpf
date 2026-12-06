namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The panel a Pivot template puts its header items on. It is a canvas: the children sit at their Canvas.Left and
/// Canvas.Top. The layer's <see cref="Pivot"/> draws and arranges its own header strip, so this panel does no header
/// layout of its own.
/// </summary>
public sealed class PivotHeaderPanel : Canvas
{
	public PivotHeaderPanel()
	{
	}
}

/// <summary>A header of a pivot item: a content control the Pivot template uses for each header.</summary>
public class PivotHeaderItem : ContentControl
{
	public PivotHeaderItem()
	{
	}
}
