using System;
using WpfAutomation = System.Windows.Automation;

namespace Microsoft.UI.Xaml.Automation.Peers;

public enum AutomationNotificationKind
{
	ItemAdded = 0,
	ItemRemoved = 1,
	ActionCompleted = 2,
	ActionAborted = 3,
	Other = 4,
}

public enum AutomationNotificationProcessing
{
	ImportantAll = 0,
	ImportantMostRecent = 1,
	All = 2,
	MostRecent = 3,
	CurrentThenMostRecent = 4,
}

public partial class AutomationPeer
{
	/// <summary>
	/// Raises a UI Automation notification. The engine announces <paramref name="displayString"/> through the GTK
	/// accessibility tree (important processing as a high-priority announcement) and passes the notification on to
	/// the engine's own listeners. A peer the engine has not adopted yet raises nothing.
	/// </summary>
	public void RaiseNotificationEvent(AutomationNotificationKind notificationKind,
		AutomationNotificationProcessing notificationProcessing, string displayString, string activityId)
	{
		EngineOrBridge?.RaiseNotificationEvent(
			(WpfAutomation.AutomationNotificationKind)Enum.Parse(
				typeof(WpfAutomation.AutomationNotificationKind), notificationKind.ToString()),
			(WpfAutomation.AutomationNotificationProcessing)Enum.Parse(
				typeof(WpfAutomation.AutomationNotificationProcessing), notificationProcessing.ToString()),
			displayString, activityId);
	}
}
