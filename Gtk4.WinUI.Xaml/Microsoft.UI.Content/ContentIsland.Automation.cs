using System.Collections.Generic;
using System.Linq;
using global::Windows.Foundation;

namespace Microsoft.UI.Content;

public partial class ContentIsland
{
	readonly List<DesktopPopupSiteBridge> _popups = new List<DesktopPopupSiteBridge>();

	/// <summary>
	/// Raised when the site asks for the provider this island offers (<c>ChildSiteLink.AutomationProvider</c>).
	/// A window's island has no site that asks: nothing reads UI Automation providers through a native host here.
	/// </summary>
	public event TypedEventHandler<ContentIsland, ContentIslandAutomationProviderRequestedEventArgs>?
		AutomationProviderRequested;

	/// <summary>What the site of the island offers; <see cref="ContentAutomationOptions.None"/> when not linked.</summary>
	public ContentAutomationOptions AutomationOption => _link?.AutomationOption ?? ContentAutomationOptions.None;

	/// <summary>The provider the site answers for the root of the fragment this island is in, or null.</summary>
	public object FragmentRootAutomationProvider => _link?.RequestProvider(AutomationProviderKind.FragmentRoot)!;

	public object NextSiblingAutomationProvider => _link?.RequestProvider(AutomationProviderKind.NextSibling)!;

	public object ParentAutomationProvider => _link?.RequestProvider(AutomationProviderKind.Parent)!;

	public object PreviousSiblingAutomationProvider => _link?.RequestProvider(AutomationProviderKind.PreviousSibling)!;

	/// <summary>The popups owned by this island, bottom first.</summary>
	public IEnumerable<DesktopPopupSiteBridge> Popups => _popups.ToArray();

	internal void AddPopup(DesktopPopupSiteBridge popup) => _popups.Add(popup);

	internal void RemovePopup(DesktopPopupSiteBridge popup) => _popups.Remove(popup);

	/// <summary>Asks the island's own handlers for the provider it offers its site.</summary>
	internal object? RequestOwnAutomationProvider()
	{
		var handlers = AutomationProviderRequested;
		if (handlers == null)
			return null;
		var args = new ContentIslandAutomationProviderRequestedEventArgs();
		foreach (var handler in handlers.GetInvocationList())
		{
			((TypedEventHandler<ContentIsland, ContentIslandAutomationProviderRequestedEventArgs>)handler)(this, args);
			if (args.Handled)
				return args.AutomationProvider;
		}
		return null;
	}
}

public partial class ContentSiteView
{
	public ContentAutomationOptions AutomationOption => _link.AutomationOption;
}

public partial class ContentIslandEnvironment
{
	/// <summary>Raised when the site notified a changed setting (<c>ContentSiteEnvironment.NotifySettingChanged</c>).</summary>
	public event TypedEventHandler<ContentIslandEnvironment, ContentEnvironmentSettingChangedEventArgs>? SettingChanged;

	internal void RaiseSettingChanged(string setting) =>
		SettingChanged?.Invoke(this, new ContentEnvironmentSettingChangedEventArgs(setting));
}
