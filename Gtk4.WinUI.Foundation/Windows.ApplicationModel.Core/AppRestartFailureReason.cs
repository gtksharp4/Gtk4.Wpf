namespace Windows.ApplicationModel.Core;

public enum AppRestartFailureReason
{
	RestartPending = 0,
	NotInForeground = 1,
	InvalidUser = 2,
	Other = 3,
}
