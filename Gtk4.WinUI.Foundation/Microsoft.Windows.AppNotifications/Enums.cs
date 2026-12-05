namespace Microsoft.Windows.AppNotifications;

public enum AppNotificationPriority
{
	Default = 0,
	High = 1,
}

public enum AppNotificationProgressResult
{
	Succeeded = 0,
	AppNotificationNotFound = 1,
	Unsupported = 2,
}

public enum AppNotificationSetting
{
	Enabled = 0,
	DisabledForApplication = 1,
	DisabledForUser = 2,
	DisabledByGroupPolicy = 3,
	DisabledByManifest = 4,
	Unsupported = 5,
}
