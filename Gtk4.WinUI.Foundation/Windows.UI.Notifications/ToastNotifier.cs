using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.UI.Dispatching;
using Microsoft.Windows.AppNotifications;
using Windows.Foundation.Collections;

namespace Windows.UI.Notifications;

/// <summary>
/// Shows toasts through <see cref="AppNotificationManager"/>, so they appear where that manager has a backend (GLib
/// notifications on Linux and macOS) and nowhere else. Only the title and the body of the toast reach the desktop.
/// <c>Activated</c> is raised when the notification or one of its buttons is clicked, for the toast whose launch or
/// button arguments match (otherwise the most recent toast with a handler); <c>Dismissed</c> is raised with
/// <see cref="ToastDismissalReason.ApplicationHidden"/> by <see cref="Hide"/> only, the desktop reports no dismissals.
/// </summary>
public sealed class ToastNotifier
{
	internal static readonly object Gate = new object();
	internal static readonly List<Shown> ShownToasts = new List<Shown>();
	static bool _hooked;

	static readonly List<Scheduled> _scheduled = new List<Scheduled>();

	internal ToastNotifier()
	{
	}

	/// <summary>Enabled when a backend shows notifications, otherwise disabled for the application.</summary>
	public NotificationSetting Setting =>
		AppNotificationManager.IsSupported() ? NotificationSetting.Enabled : NotificationSetting.DisabledForApplication;

	public void Show(ToastNotification notification)
	{
		if (notification == null) throw new ArgumentNullException(nameof(notification));
		Hook();
		var app = new AppNotification(notification.Content.GetXml())
		{
			Tag = notification.Tag,
			Group = notification.Group,
			SuppressDisplay = notification.SuppressPopup,
			ExpiresOnReboot = notification.ExpiresOnReboot,
			Priority = notification.Priority == ToastNotificationPriority.High
				? AppNotificationPriority.High
				: AppNotificationPriority.Default,
		};
		if (notification.ExpirationTime.HasValue)
			app.Expiration = notification.ExpirationTime.Value;
		lock (Gate)
		{
			ShownToasts.RemoveAll(s => ReferenceEquals(s.Toast, notification));
			ShownToasts.Add(new Shown(notification, app));
		}
		try
		{
			AppNotificationManager.Default.Show(app);
		}
		catch (Exception ex)
		{
			notification.RaiseFailed(ex);
		}
	}

	public void Hide(ToastNotification notification)
	{
		if (notification == null) throw new ArgumentNullException(nameof(notification));
		Shown? found;
		lock (Gate)
		{
			found = ShownToasts.FirstOrDefault(s => ReferenceEquals(s.Toast, notification));
			if (found != null)
				ShownToasts.Remove(found);
		}
		if (found == null)
			return;
		_ = AppNotificationManager.Default.RemoveByIdAsync(found.App.Id);
		notification.RaiseDismissed(ToastDismissalReason.ApplicationHidden);
	}

	/// <summary>
	/// Shows the toast at its delivery time while the process runs; a schedule does not survive the process. The
	/// toast is shown on the dispatcher queue of the thread that scheduled it, when that thread has one.
	/// </summary>
	public void AddToSchedule(ScheduledToastNotification scheduledToast)
	{
		if (scheduledToast == null) throw new ArgumentNullException(nameof(scheduledToast));
		var queue = DispatcherQueue.GetForCurrentThread();
		var due = scheduledToast.DeliveryTime - DateTimeOffset.Now;
		if (due < TimeSpan.Zero)
			throw new ArgumentException("The delivery time is in the past.", nameof(scheduledToast));
		var entry = new Scheduled(scheduledToast);
		entry.Timer = new Timer(_ =>
		{
			void Deliver()
			{
				lock (_scheduled)
					if (!_scheduled.Remove(entry))
						return;
				entry.Timer?.Dispose();
				var toast = new ToastNotification(scheduledToast.Content)
				{
					Tag = scheduledToast.Tag,
					Group = scheduledToast.Group,
					SuppressPopup = scheduledToast.SuppressPopup,
					ExpirationTime = scheduledToast.ExpirationTime,
				};
				Show(toast);
			}

			// Timer periods are limited to about 49 days, so long delays are armed in steps.
			if (scheduledToast.DeliveryTime - DateTimeOffset.Now > TimeSpan.FromMilliseconds(50))
			{
				Arm(entry, scheduledToast.DeliveryTime);
				return;
			}
			if (queue == null || !queue.TryEnqueue(Deliver))
				Deliver();
		}, null, Timeout.Infinite, Timeout.Infinite);
		lock (_scheduled)
			_scheduled.Add(entry);
		Arm(entry, scheduledToast.DeliveryTime);
	}

	static void Arm(Scheduled entry, DateTimeOffset delivery)
	{
		var left = delivery - DateTimeOffset.Now;
		var step = left <= TimeSpan.Zero ? TimeSpan.Zero : left > TimeSpan.FromDays(30) ? TimeSpan.FromDays(30) : left;
		try
		{
			entry.Timer?.Change(step, Timeout.InfiniteTimeSpan);
		}
		catch (ObjectDisposedException)
		{
		}
	}

	public void RemoveFromSchedule(ScheduledToastNotification scheduledToast)
	{
		if (scheduledToast == null) throw new ArgumentNullException(nameof(scheduledToast));
		lock (_scheduled)
		{
			var entry = _scheduled.FirstOrDefault(s => ReferenceEquals(s.Toast, scheduledToast));
			if (entry == null)
				return;
			_scheduled.Remove(entry);
			entry.Timer?.Dispose();
		}
	}

	public IReadOnlyList<ScheduledToastNotification> GetScheduledToastNotifications()
	{
		lock (_scheduled)
			return _scheduled.Select(s => s.Toast).ToList();
	}

	public NotificationUpdateResult Update(NotificationData data, string tag) => Update(data, tag, string.Empty);

	/// <summary>Updates the progress of a shown toast; only <c>progressValue</c>, <c>progressStatus</c> and <c>progressTitle</c> values reach the backend.</summary>
	public NotificationUpdateResult Update(NotificationData data, string tag, string group)
	{
		if (data == null) throw new ArgumentNullException(nameof(data));
		if (tag == null) throw new ArgumentNullException(nameof(tag));
		if (!AppNotificationManager.IsSupported())
			return NotificationUpdateResult.Failed;
		var progress = new AppNotificationProgressData(data.SequenceNumber);
		data.Values.TryGetValue("progressValue", out var value);
		if (value != null && double.TryParse(value, global::System.Globalization.NumberStyles.Float,
			global::System.Globalization.CultureInfo.InvariantCulture, out var number))
			progress.Value = number;
		if (data.Values.TryGetValue("progressStatus", out var status))
			progress.Status = status;
		if (data.Values.TryGetValue("progressTitle", out var title))
			progress.Title = title;
		var result = AppNotificationManager.Default.UpdateAsync(progress, tag, group ?? string.Empty).GetResults();
		return result == AppNotificationProgressResult.Succeeded ? NotificationUpdateResult.Succeeded
			: result == AppNotificationProgressResult.AppNotificationNotFound ? NotificationUpdateResult.NotificationNotFound
			: NotificationUpdateResult.Failed;
	}

	static void Hook()
	{
		lock (Gate)
		{
			if (_hooked)
				return;
			_hooked = true;
		}
		AppNotificationManager.Default.NotificationInvoked += (sender, args) => Activate(args);
	}

	static void Activate(AppNotificationActivatedEventArgs args)
	{
		ToastNotification? target;
		lock (Gate)
		{
			var candidates = ShownToasts.Where(s => s.Toast.HasActivatedHandler).ToList();
			target = (candidates.LastOrDefault(s => s.App.Payload.Contains(args.Argument ?? "\0")) ?? candidates.LastOrDefault())
				?.Toast;
		}
		if (target == null)
			return;
		var input = new ValueSet();
		foreach (var pair in args.UserInput)
			input[pair.Key] = pair.Value;
		target.RaiseActivated(new ToastActivatedEventArgs(args.Argument ?? string.Empty, input));
	}

	internal sealed class Shown
	{
		public Shown(ToastNotification toast, AppNotification app)
		{
			Toast = toast;
			App = app;
		}

		public ToastNotification Toast { get; }

		public AppNotification App { get; }
	}

	sealed class Scheduled
	{
		public Scheduled(ScheduledToastNotification toast)
		{
			Toast = toast;
		}

		public ScheduledToastNotification Toast { get; }

		public Timer? Timer { get; set; }
	}
}
