using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Windows.AppNotifications;
using Windows.Data.Xml.Dom;

namespace Windows.UI.Notifications;

public static class ToastNotificationManager
{
	public static ToastNotificationHistory History { get; } = new ToastNotificationHistory();

	public static ToastNotifier CreateToastNotifier() => new ToastNotifier();

	/// <summary>A notifier; the application identifier is ignored (the one backend serves the application).</summary>
	public static ToastNotifier CreateToastNotifier(string applicationId) => new ToastNotifier();

	/// <summary>
	/// The XML of a toast template: a binding with the image slot (image templates) and the text slots of the template
	/// (one for 01, two for 02 and 03, three for 04).
	/// </summary>
	public static XmlDocument GetTemplateContent(ToastTemplateType type)
	{
		if (!Enum.IsDefined(typeof(ToastTemplateType), type))
			throw new ArgumentOutOfRangeException(nameof(type));
		var name = type.ToString();
		var texts = name.EndsWith("01", StringComparison.Ordinal) ? 1 : name.EndsWith("04", StringComparison.Ordinal) ? 3 : 2;
		var hasImage = name.StartsWith("ToastImage", StringComparison.Ordinal);
		var xml = "<toast><visual><binding template=\"" + name + "\">"
			+ (hasImage ? "<image id=\"1\" src=\"\" alt=\"\"/>" : string.Empty)
			+ string.Concat(Enumerable.Range(1, texts).Select(i => "<text id=\"" + i + "\"></text>"))
			+ "</binding></visual></toast>";
		var document = new XmlDocument();
		document.LoadXml(xml);
		return document;
	}

	public static void ConfigureNotificationMirroring(NotificationMirroring value)
	{
	}
}

/// <summary>The toasts this process showed and has not hidden; the desktop's own history is not readable.</summary>
public sealed class ToastNotificationHistory
{
	internal ToastNotificationHistory()
	{
	}

	public IReadOnlyList<ToastNotification> GetHistory()
	{
		lock (ToastNotifier.Gate)
			return ToastNotifier.ShownToasts.Select(s => s.Toast).ToList();
	}

	public IReadOnlyList<ToastNotification> GetHistory(string applicationId) => GetHistory();

	public void Remove(string tag) => Remove(tag, string.Empty);

	public void Remove(string tag, string group) => RemoveWhere(s => s.Toast.Tag == tag && s.Toast.Group == group);

	public void Remove(string tag, string group, string applicationId) => Remove(tag, group);

	public void RemoveGroup(string group) => RemoveWhere(s => s.Toast.Group == group);

	public void RemoveGroup(string group, string applicationId) => RemoveGroup(group);

	public void Clear() => RemoveWhere(s => true);

	public void Clear(string applicationId) => Clear();

	static void RemoveWhere(Func<ToastNotifier.Shown, bool> match)
	{
		List<ToastNotifier.Shown> removed;
		lock (ToastNotifier.Gate)
		{
			removed = ToastNotifier.ShownToasts.Where(match).ToList();
			foreach (var s in removed)
				ToastNotifier.ShownToasts.Remove(s);
		}
		foreach (var s in removed)
			_ = AppNotificationManager.Default.RemoveByIdAsync(s.App.Id);
	}
}
