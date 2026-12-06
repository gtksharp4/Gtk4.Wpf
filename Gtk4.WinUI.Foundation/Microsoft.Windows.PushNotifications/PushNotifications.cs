using System;
using Gtk4.WinUI.Internal;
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
/// A push notification delivered to the app. The layer has no push service, so it is never raised; only the payload
/// is modelled (the background task deferral and cancellation of the real type belong to the background task
/// surface, which this layer does not have).
/// </summary>
public sealed class PushNotificationReceivedEventArgs
{
	internal PushNotificationReceivedEventArgs(byte[] payload)
	{
		Payload = payload;
	}

	public byte[] Payload { get; }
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
