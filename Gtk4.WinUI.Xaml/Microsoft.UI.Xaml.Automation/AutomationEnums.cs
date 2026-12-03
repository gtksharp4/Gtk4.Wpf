namespace Microsoft.UI.Xaml.Automation;

public enum ToggleState
{
	Off = 0,
	On = 1,
	Indeterminate = 2,
}

public enum ExpandCollapseState
{
	Collapsed = 0,
	Expanded = 1,
	PartiallyExpanded = 2,
	LeafNode = 3,
}

public enum ScrollAmount
{
	LargeDecrement = 0,
	SmallDecrement = 1,
	NoAmount = 2,
	LargeIncrement = 3,
	SmallIncrement = 4,
}
