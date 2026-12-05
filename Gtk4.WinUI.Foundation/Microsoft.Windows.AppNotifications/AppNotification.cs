using System;
using System.Collections.Generic;
using Microsoft.Windows.AppNotifications.Builder;

namespace Microsoft.Windows.AppNotifications;

/// <summary>A notification: its toast XML <see cref="Payload"/> and the settings the manager applies to it.</summary>
public sealed class AppNotification
{
	public AppNotification(string payload)
	{
		Payload = payload ?? throw new ArgumentNullException(nameof(payload));
	}

	public string Payload { get; }

	/// <summary>Zero until <see cref="AppNotificationManager.Show"/> assigns it.</summary>
	public uint Id { get; internal set; }

	public string Tag { get; set; } = string.Empty;

	public string Group { get; set; } = string.Empty;

	public DateTimeOffset Expiration { get; set; } = DateTimeOffset.MaxValue;

	public bool ExpiresOnReboot { get; set; }

	public AppNotificationPriority Priority { get; set; }

	public AppNotificationProgressData? Progress { get; set; }

	public bool SuppressDisplay { get; set; }
}

public sealed class AppNotificationProgressData
{
	public AppNotificationProgressData(uint sequenceNumber)
	{
		SequenceNumber = sequenceNumber;
	}

	public uint SequenceNumber { get; set; }

	public string Status { get; set; } = string.Empty;

	public string Title { get; set; } = string.Empty;

	public double Value { get; set; }

	public string ValueStringOverride { get; set; } = string.Empty;
}

/// <summary>What <c>NotificationInvoked</c> reports: the arguments the clicked button or the toast carried, and any input.</summary>
public sealed class AppNotificationActivatedEventArgs
{
	internal AppNotificationActivatedEventArgs(
		string argument, IDictionary<string, string> arguments, IDictionary<string, string> userInput)
	{
		Argument = argument;
		Arguments = arguments;
		UserInput = userInput;
	}

	public string Argument { get; }

	public IDictionary<string, string> Arguments { get; }

	public IDictionary<string, string> UserInput { get; }
}
