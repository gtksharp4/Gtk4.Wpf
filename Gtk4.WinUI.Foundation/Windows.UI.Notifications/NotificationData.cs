using System;
using System.Collections.Generic;

namespace Windows.UI.Notifications;

/// <summary>Values for the bound fields of a toast, with a sequence number that orders updates.</summary>
public sealed class NotificationData
{
	public NotificationData()
	{
	}

	public NotificationData(IEnumerable<KeyValuePair<string, string>> initialValues, uint sequenceNumber)
		: this(initialValues)
	{
		SequenceNumber = sequenceNumber;
	}

	public NotificationData(IEnumerable<KeyValuePair<string, string>> initialValues)
	{
		if (initialValues == null)
			throw new ArgumentNullException(nameof(initialValues));
		foreach (var pair in initialValues)
			Values[pair.Key] = pair.Value;
	}

	public uint SequenceNumber { get; set; }

	public IDictionary<string, string> Values { get; } = new Dictionary<string, string>();
}
