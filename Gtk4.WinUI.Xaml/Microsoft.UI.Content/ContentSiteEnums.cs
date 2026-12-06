namespace Microsoft.UI.Content;

/// <summary>What a bridge does with the size of its content and its parent window.</summary>
public enum ContentSizePolicy
{
	None = 0,
	ResizeContentToParentWindow = 1,
	ResizeParentWindowToContent = 2,
}

/// <summary>What a popup's position is relative to.</summary>
public enum PopupAnchor
{
	None = 0,
	TopLevelWindow = 1,
	ParentIsland = 2,
}

/// <summary>Which UI Automation tree an island offers its site.</summary>
[global::System.Flags]
public enum ContentAutomationOptions
{
	None = 0,
	FrameworkBased = 1,
	FragmentBased = 2,
}
