namespace Microsoft.UI.Xaml.Automation.Peers;

public enum AutomationLandmarkType
{
	None = 0,
	Custom = 1,
	Form = 2,
	Main = 3,
	Navigation = 4,
	Search = 5,
}

public enum AutomationNavigationDirection
{
	Parent = 0,
	NextSibling = 1,
	PreviousSibling = 2,
	FirstChild = 3,
	LastChild = 4,
}

public enum AutomationStructureChangeType
{
	ChildAdded = 0,
	ChildRemoved = 1,
	ChildrenInvalidated = 2,
	ChildrenBulkAdded = 3,
	ChildrenBulkRemoved = 4,
	ChildrenReordered = 5,
}
