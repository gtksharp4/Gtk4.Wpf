using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Data.Xml.Dom;

namespace Windows.UI.Notifications;

public sealed class TileNotification
{
	public TileNotification(XmlDocument content)
	{
		Content = content ?? throw new ArgumentNullException(nameof(content));
	}

	public XmlDocument Content { get; }

	public DateTimeOffset? ExpirationTime { get; set; }

	public string Tag { get; set; } = string.Empty;
}

public sealed class BadgeNotification
{
	public BadgeNotification(XmlDocument content)
	{
		Content = content ?? throw new ArgumentNullException(nameof(content));
	}

	public XmlDocument Content { get; }

	public DateTimeOffset? ExpirationTime { get; set; }
}

/// <summary>Tiles have no counterpart on GTK desktops: every update is accepted and dropped.</summary>
public sealed class TileUpdater
{
	internal TileUpdater()
	{
	}

	public NotificationSetting Setting => NotificationSetting.DisabledForApplication;

	public void Update(TileNotification notification)
	{
		if (notification == null) throw new ArgumentNullException(nameof(notification));
	}

	public void Clear()
	{
	}

	public void EnableNotificationQueue(bool enable)
	{
	}

	public void EnableNotificationQueueForSquare150x150(bool enable)
	{
	}

	public void EnableNotificationQueueForWide310x150(bool enable)
	{
	}

	public void EnableNotificationQueueForSquare310x310(bool enable)
	{
	}

	public void StartPeriodicUpdate(Uri tileContent, PeriodicUpdateRecurrence requestedInterval)
	{
	}

	public void StartPeriodicUpdate(Uri tileContent, DateTimeOffset startTime, PeriodicUpdateRecurrence requestedInterval)
	{
	}

	public void StartPeriodicUpdateBatch(IEnumerable<Uri> tileContents, PeriodicUpdateRecurrence requestedInterval)
	{
	}

	public void StartPeriodicUpdateBatch(
		IEnumerable<Uri> tileContents, DateTimeOffset startTime, PeriodicUpdateRecurrence requestedInterval)
	{
	}

	public void StopPeriodicUpdate()
	{
	}
}

public static class TileUpdateManager
{
	public static TileUpdater CreateTileUpdaterForApplication() => new TileUpdater();

	public static TileUpdater CreateTileUpdaterForApplication(string applicationId) => new TileUpdater();

	public static TileUpdater CreateTileUpdaterForSecondaryTile(string tileId) => new TileUpdater();

	/// <summary>
	/// The XML of a tile template: a binding with the template name, one image slot for image templates (five for
	/// collections) and four text slots. The slots are a shape for code that fills them in; tiles are not shown.
	/// </summary>
	public static XmlDocument GetTemplateContent(TileTemplateType type)
	{
		if (!Enum.IsDefined(typeof(TileTemplateType), type))
			throw new ArgumentOutOfRangeException(nameof(type));
		var name = type.ToString();
		var images = name.Contains("ImageCollection") ? 5 : name.Contains("Image") ? 1 : 0;
		var xml = "<tile><visual><binding template=\"" + name + "\">"
			+ string.Concat(Enumerable.Range(1, images).Select(i => "<image id=\"" + i + "\" src=\"\" alt=\"\"/>"))
			+ string.Concat(Enumerable.Range(1, 4).Select(i => "<text id=\"" + i + "\"></text>"))
			+ "</binding></visual></tile>";
		var document = new XmlDocument();
		document.LoadXml(xml);
		return document;
	}
}

/// <summary>Badges have no counterpart on GTK desktops: every update is accepted and dropped.</summary>
public sealed class BadgeUpdater
{
	internal BadgeUpdater()
	{
	}

	public void Update(BadgeNotification notification)
	{
		if (notification == null) throw new ArgumentNullException(nameof(notification));
	}

	public void Clear()
	{
	}

	public void StartPeriodicUpdate(Uri badgeContent, PeriodicUpdateRecurrence requestedInterval)
	{
	}

	public void StartPeriodicUpdate(Uri badgeContent, DateTimeOffset startTime, PeriodicUpdateRecurrence requestedInterval)
	{
	}

	public void StopPeriodicUpdate()
	{
	}
}

public static class BadgeUpdateManager
{
	public static BadgeUpdater CreateBadgeUpdaterForApplication() => new BadgeUpdater();

	public static BadgeUpdater CreateBadgeUpdaterForApplication(string applicationId) => new BadgeUpdater();

	public static BadgeUpdater CreateBadgeUpdaterForSecondaryTile(string tileId) => new BadgeUpdater();

	/// <summary>The XML of a badge template: a <c>badge</c> element with an empty value.</summary>
	public static XmlDocument GetTemplateContent(BadgeTemplateType type)
	{
		if (!Enum.IsDefined(typeof(BadgeTemplateType), type))
			throw new ArgumentOutOfRangeException(nameof(type));
		var document = new XmlDocument();
		document.LoadXml("<badge value=\"\"/>");
		return document;
	}
}
