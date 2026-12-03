using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Controls;

public enum NavigationViewDisplayMode
{
	Minimal = 0,
	Compact = 1,
	Expanded = 2,
}

public enum NavigationViewPaneDisplayMode
{
	Auto = 0,
	Left = 1,
	Top = 2,
	LeftCompact = 3,
	LeftMinimal = 4,
}

public enum NavigationViewBackButtonVisible
{
	Collapsed = 0,
	Visible = 1,
	Auto = 2,
}

public sealed class NavigationViewBackRequestedEventArgs
{
	internal NavigationViewBackRequestedEventArgs()
	{
	}
}

public sealed class NavigationViewItemInvokedEventArgs
{
	public NavigationViewItemInvokedEventArgs()
	{
	}

	public object InvokedItem { get; internal set; } = null!;

	public NavigationViewItemBase InvokedItemContainer { get; internal set; } = null!;

	public bool IsSettingsInvoked { get; internal set; }

	public NavigationTransitionInfo RecommendedNavigationTransitionInfo { get; internal set; } = null!;
}

public sealed class NavigationViewSelectionChangedEventArgs
{
	internal NavigationViewSelectionChangedEventArgs()
	{
	}

	public object SelectedItem { get; internal set; } = null!;

	public NavigationViewItemBase SelectedItemContainer { get; internal set; } = null!;

	public bool IsSettingsSelected { get; internal set; }

	public NavigationTransitionInfo RecommendedNavigationTransitionInfo { get; internal set; } = null!;
}

public sealed class NavigationViewDisplayModeChangedEventArgs
{
	internal NavigationViewDisplayModeChangedEventArgs()
	{
	}

	public NavigationViewDisplayMode DisplayMode { get; internal set; }
}

public sealed class NavigationViewPaneClosingEventArgs
{
	internal NavigationViewPaneClosingEventArgs()
	{
	}

	public bool Cancel { get; set; }
}

public sealed class NavigationViewItemExpandingEventArgs
{
	internal NavigationViewItemExpandingEventArgs()
	{
	}

	public object ExpandingItem { get; internal set; } = null!;

	public NavigationViewItemBase ExpandingItemContainer { get; internal set; } = null!;
}

public sealed class NavigationViewItemCollapsedEventArgs
{
	internal NavigationViewItemCollapsedEventArgs()
	{
	}

	public object CollapsedItem { get; internal set; } = null!;

	public NavigationViewItemBase CollapsedItemContainer { get; internal set; } = null!;
}
