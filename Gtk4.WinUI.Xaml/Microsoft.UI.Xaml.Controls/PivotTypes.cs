namespace Microsoft.UI.Xaml.Controls;

public enum PivotSlideInAnimationGroup
{
	Default = 0,
	GroupOne = 1,
	GroupTwo = 2,
	GroupThree = 3,
}

public enum PivotHeaderFocusVisualPlacement
{
	ItemHeaders = 0,
	SelectedItemHeader = 1,
}

public sealed class PivotItemEventArgs
{
	public PivotItemEventArgs()
	{
	}

	public PivotItem Item { get; set; } = null!;
}
