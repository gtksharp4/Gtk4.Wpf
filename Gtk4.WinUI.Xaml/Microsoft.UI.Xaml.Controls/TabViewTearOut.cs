using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Arguments of TabView.TabTearOutWindowRequested. The layer cannot tear a tab out into a window of its own, so the
/// event is never raised.
/// </summary>
public sealed class TabViewTabTearOutWindowRequestedEventArgs
{
	internal TabViewTabTearOutWindowRequestedEventArgs(object[] items, UIElement[] tabs)
	{
		Items = items;
		Tabs = tabs;
	}

	public object[] Items { get; }

	public Microsoft.UI.WindowId NewWindowId { get; set; }

	public UIElement[] Tabs { get; }
}

/// <summary>Arguments of TabView.TabTearOutRequested; never raised (see TabViewTabTearOutWindowRequestedEventArgs).</summary>
public sealed class TabViewTabTearOutRequestedEventArgs
{
	internal TabViewTabTearOutRequestedEventArgs(object[] items, UIElement[] tabs, Microsoft.UI.WindowId newWindowId)
	{
		Items = items;
		Tabs = tabs;
		NewWindowId = newWindowId;
	}

	public object[] Items { get; }

	public Microsoft.UI.WindowId NewWindowId { get; }

	public UIElement[] Tabs { get; }
}

/// <summary>Arguments of TabView.ExternalTornOutTabsDropping; never raised (see TabViewTabTearOutWindowRequestedEventArgs).</summary>
public sealed class TabViewExternalTornOutTabsDroppingEventArgs
{
	internal TabViewExternalTornOutTabsDroppingEventArgs(object[] items, UIElement[] tabs, int dropIndex)
	{
		Items = items;
		Tabs = tabs;
		DropIndex = dropIndex;
	}

	public bool AllowDrop { get; set; }

	public int DropIndex { get; }

	public object[] Items { get; }

	public UIElement[] Tabs { get; }
}

/// <summary>Arguments of TabView.ExternalTornOutTabsDropped; never raised (see TabViewTabTearOutWindowRequestedEventArgs).</summary>
public sealed class TabViewExternalTornOutTabsDroppedEventArgs
{
	internal TabViewExternalTornOutTabsDroppedEventArgs(object[] items, UIElement[] tabs, int dropIndex)
	{
		Items = items;
		Tabs = tabs;
		DropIndex = dropIndex;
	}

	public int DropIndex { get; }

	public object[] Items { get; }

	public UIElement[] Tabs { get; }
}

/// <summary>
/// The tear-out events of the TabView. A tab cannot leave the window in the layer (CanTearOutTabs is stored), so
/// subscribing is allowed and the events are never raised.
/// </summary>
public partial class TabView
{
	public event TypedEventHandler<TabView, TabViewTabTearOutWindowRequestedEventArgs> TabTearOutWindowRequested
	{
		add { }
		remove { }
	}

	public event TypedEventHandler<TabView, TabViewTabTearOutRequestedEventArgs> TabTearOutRequested
	{
		add { }
		remove { }
	}

	public event TypedEventHandler<TabView, TabViewExternalTornOutTabsDroppingEventArgs> ExternalTornOutTabsDropping
	{
		add { }
		remove { }
	}

	public event TypedEventHandler<TabView, TabViewExternalTornOutTabsDroppedEventArgs> ExternalTornOutTabsDropped
	{
		add { }
		remove { }
	}
}
