namespace Windows.UI.Notifications;

public enum ToastTemplateType
{
	ToastImageAndText01 = 0,
	ToastImageAndText02 = 1,
	ToastImageAndText03 = 2,
	ToastImageAndText04 = 3,
	ToastText01 = 4,
	ToastText02 = 5,
	ToastText03 = 6,
	ToastText04 = 7,
}

public enum ToastDismissalReason
{
	UserCanceled = 0,
	ApplicationHidden = 1,
	TimedOut = 2,
}

public enum NotificationSetting
{
	Enabled = 0,
	DisabledForApplication = 1,
	DisabledForUser = 2,
	DisabledByGroupPolicy = 3,
	DisabledByManifest = 4,
}

public enum ToastNotificationPriority
{
	Default = 0,
	High = 1,
}

public enum NotificationMirroring
{
	Allowed = 0,
	Disabled = 1,
}

public enum NotificationUpdateResult
{
	Succeeded = 0,
	Failed = 1,
	NotificationNotFound = 2,
}

public enum BadgeTemplateType
{
	BadgeGlyph = 0,
	BadgeNumber = 1,
}
