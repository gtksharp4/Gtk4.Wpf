using System;
using Microsoft.UI.Dispatching;
using global::Windows.Foundation;

namespace Microsoft.UI.Content;

public interface IContentSiteBridge : IDisposable
{
	DispatcherQueue DispatcherQueue { get; }

	ContentLayoutDirection? LayoutDirectionOverride { get; set; }

	float OverrideScale { get; set; }
}

public interface IContentSiteInput
{
	bool ProcessesKeyboardInput { get; set; }

	bool ProcessesPointerInput { get; set; }
}

public interface IContentSiteLink
{
	ContentIsland Parent { get; }
}

public interface IContentSiteAutomation
{
	ContentAutomationOptions AutomationOption { get; set; }

	object AutomationProvider { get; }

	event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>
		FragmentRootAutomationProviderRequested;

	event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>
		NextSiblingAutomationProviderRequested;

	event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>
		ParentAutomationProviderRequested;

	event TypedEventHandler<IContentSiteAutomation, ContentSiteAutomationProviderRequestedEventArgs>
		PreviousSiblingAutomationProviderRequested;
}
