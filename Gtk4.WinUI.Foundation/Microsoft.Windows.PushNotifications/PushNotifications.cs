using System;
using Gtk4.WinUI.Internal;
using global::Windows.ApplicationModel.Background;
using global::Windows.Foundation;

namespace Microsoft.Windows.PushNotifications;

public enum PushNotificationChannelStatus
{
	InProgress = 0,
	InProgressRetry = 1,
	CompletedSuccess = 2,
	CompletedFailure = 3,
}

public struct PushNotificationCreateChannelStatus
{
	public PushNotificationCreateChannelStatus(PushNotificationChannelStatus _status, Exception _extendedError,
		uint _retryCount)
	{
		status = _status;
		extendedError = _extendedError;
		retryCount = _retryCount;
	}

	public PushNotificationChannelStatus status;

	public Exception extendedError;

	public uint retryCount;
}

/// <summary>A channel the Windows Push Notification Service delivers to; there is none on this layer.</summary>
public sealed class PushNotificationChannel
{
	internal PushNotificationChannel(Uri uri, DateTimeOffset expirationTime)
	{
		Uri = uri;
		ExpirationTime = expirationTime;
	}

	public DateTimeOffset ExpirationTime { get; }

	public Uri Uri { get; }

	public void Close()
	{
	}
}

public sealed class PushNotificationCreateChannelResult
{
	internal PushNotificationCreateChannelResult(PushNotificationChannel? channel, Exception? error,
		PushNotificationChannelStatus status)
	{
		Channel = channel!;
		ExtendedError = error!;
		Status = status;
	}

	public PushNotificationChannel Channel { get; }

	public Exception ExtendedError { get; }

	public PushNotificationChannelStatus Status { get; }
}

/// <summary>
/// A push notification delivered to the app. The layer has no push service, so the manager never raises it; the type
/// still follows the real shape for code that creates the arguments itself (tests, forwarding). A deferral from
/// <see cref="GetDeferral"/> is how the handler keeps the (background) work alive past the handler's return:
/// <see cref="IsCompleted"/> turns true once every deferral taken is completed. <see cref="Canceled"/> is raised by
/// <see cref="Cancel"/>, which the host calls when it ends the task early.
/// </summary>
public sealed class PushNotificationReceivedEventArgs
{
	int _deferrals;
	BackgroundTaskCanceledEventHandler? _canceled;

	internal PushNotificationReceivedEventArgs(byte[] payload)
	{
		Payload = payload;
	}

	public byte[] Payload { get; }

	/// <summary>False while a deferral taken from <see cref="GetDeferral"/> is not completed.</summary>
	internal bool IsCompleted => global::System.Threading.Volatile.Read(ref _deferrals) == 0;

	public event BackgroundTaskCanceledEventHandler Canceled
	{
		add => _canceled += value;
		remove => _canceled -= value;
	}

	public BackgroundTaskDeferral GetDeferral()
	{
		global::System.Threading.Interlocked.Increment(ref _deferrals);
		return new BackgroundTaskDeferral(() => global::System.Threading.Interlocked.Decrement(ref _deferrals));
	}

	/// <summary>Tells the handlers of <see cref="Canceled"/> that the host ends the task.</summary>
	internal void Cancel(IBackgroundTaskInstance instance, BackgroundTaskCancellationReason reason) =>
		_canceled?.Invoke(instance, reason);
}

/// <summary>
/// Push notifications are delivered by the Windows Push Notification Service to a package identity, neither of
/// which exists on this layer: <see cref="IsSupported"/> is false, <see cref="CreateChannelAsync"/> completes with
/// <see cref="PushNotificationChannelStatus.CompletedFailure"/> and a <see cref="global::System.Runtime.InteropServices.COMException"/>
/// ERROR_NOT_SUPPORTED, and <see cref="Register"/> throws it. <see cref="PushReceived"/> accepts handlers and never
/// raises them; <see cref="Unregister"/> and <see cref="UnregisterAll"/> have nothing to remove.
/// </summary>
public sealed class PushNotificationManager
{
	static readonly PushNotificationManager _default = new PushNotificationManager();

	PushNotificationManager()
	{
	}

	public static PushNotificationManager Default => _default;

	public event TypedEventHandler<PushNotificationManager, PushNotificationReceivedEventArgs>? PushReceived;

	public static bool IsSupported() => false;

	public void Register() => throw PlatformErrors.NotSupported("Push notifications", PlatformErrors.NoPushService);

	public void Unregister()
	{
	}

	public void UnregisterAll()
	{
	}

	public IAsyncOperationWithProgress<PushNotificationCreateChannelResult, PushNotificationCreateChannelStatus>
		CreateChannelAsync(Guid remoteId)
	{
		var error = PlatformErrors.NotSupported("Push notifications", PlatformErrors.NoPushService);
		return AsyncWithProgress.Run<PushNotificationCreateChannelResult, PushNotificationCreateChannelStatus>(report =>
		{
			report(new PushNotificationCreateChannelStatus(PushNotificationChannelStatus.CompletedFailure, error, 0));
			return new PushNotificationCreateChannelResult(null, error, PushNotificationChannelStatus.CompletedFailure);
		});
	}

	internal void RaisePushReceived(PushNotificationReceivedEventArgs args) => PushReceived?.Invoke(this, args);
}
