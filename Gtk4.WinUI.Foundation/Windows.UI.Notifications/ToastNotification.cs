using System;
using Windows.Data.Xml.Dom;
using Windows.Foundation;

namespace Windows.UI.Notifications;

/// <summary>A toast: its XML content and the settings <see cref="ToastNotifier.Show"/> hands to the notification backend.</summary>
public sealed class ToastNotification
{
	public ToastNotification(XmlDocument content)
	{
		Content = content ?? throw new ArgumentNullException(nameof(content));
	}

	public XmlDocument Content { get; }

	public NotificationData Data { get; set; } = null!;

	public DateTimeOffset? ExpirationTime { get; set; }

	public bool ExpiresOnReboot { get; set; }

	public string Group { get; set; } = string.Empty;

	public NotificationMirroring NotificationMirroring { get; set; }

	public ToastNotificationPriority Priority { get; set; }

	public string RemoteId { get; set; } = string.Empty;

	public bool SuppressPopup { get; set; }

	public string Tag { get; set; } = string.Empty;

	public event TypedEventHandler<ToastNotification, object>? Activated;

	public event TypedEventHandler<ToastNotification, ToastDismissedEventArgs>? Dismissed;

	public event TypedEventHandler<ToastNotification, ToastFailedEventArgs>? Failed;

	internal void RaiseActivated(ToastActivatedEventArgs args) => Activated?.Invoke(this, args);

	internal void RaiseDismissed(ToastDismissalReason reason) => Dismissed?.Invoke(this, new ToastDismissedEventArgs(reason));

	internal void RaiseFailed(Exception error) => Failed?.Invoke(this, new ToastFailedEventArgs(error));

	internal bool HasActivatedHandler => Activated != null;
}

public sealed class ScheduledToastNotification
{
	public ScheduledToastNotification(XmlDocument content, DateTimeOffset deliveryTime)
	{
		Content = content ?? throw new ArgumentNullException(nameof(content));
		DeliveryTime = deliveryTime;
	}

	public ScheduledToastNotification(
		XmlDocument content, DateTimeOffset deliveryTime, TimeSpan snoozeInterval, uint maximumSnoozeCount)
		: this(content, deliveryTime)
	{
		if (snoozeInterval < TimeSpan.FromMinutes(1) || snoozeInterval > TimeSpan.FromMinutes(60))
			throw new ArgumentOutOfRangeException(nameof(snoozeInterval), "The snooze interval is 1 to 60 minutes.");
		if (maximumSnoozeCount < 1 || maximumSnoozeCount > 5)
			throw new ArgumentOutOfRangeException(nameof(maximumSnoozeCount), "The snooze count is 1 to 5.");
		SnoozeInterval = snoozeInterval;
		MaximumSnoozeCount = maximumSnoozeCount;
	}

	public XmlDocument Content { get; }

	public DateTimeOffset DeliveryTime { get; }

	public DateTimeOffset? ExpirationTime { get; set; }

	public string Group { get; set; } = string.Empty;

	public string Id { get; set; } = string.Empty;

	public uint MaximumSnoozeCount { get; }

	public NotificationMirroring NotificationMirroring { get; set; }

	public string RemoteId { get; set; } = string.Empty;

	public TimeSpan? SnoozeInterval { get; }

	public bool SuppressPopup { get; set; }

	public string Tag { get; set; } = string.Empty;
}
