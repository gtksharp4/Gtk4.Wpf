using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The rectangle of the target the tooltip points at.</summary>
public partial class ToolTip
{
	public static DependencyProperty PlacementRectProperty { get; } = DependencyProperty.Register(
		nameof(PlacementRect), typeof(Rect?), typeof(ToolTip), new PropertyMetadata(null!));

	/// <summary>
	/// A rectangle, in the coordinates of the placement target, that the tooltip is placed against instead of the whole
	/// target. Null (the default) places it against the target. Read when the tooltip opens.
	/// </summary>
	public Rect? PlacementRect
	{
		get => (Rect?)GetValue(PlacementRectProperty);
		set => SetValue(PlacementRectProperty, value!);
	}
}
