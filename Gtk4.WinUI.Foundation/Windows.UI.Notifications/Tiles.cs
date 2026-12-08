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

/// <summary>
/// Tiles have no counterpart on GTK desktops and nothing is rendered. Each update is stored per application (or secondary
/// tile) so a program or test can read it back through the internal <c>TileUpdateManager.LastUpdate</c> and
/// <c>Queued</c>; with the queue enabled up to five notifications are kept (a tag replaces the one with the same tag).
/// Periodic updates and the notification queue size flags are accepted and ignored.
/// </summary>
public sealed class TileUpdater
{
	readonly string _key;
	bool _queue;

	internal TileUpdater(string key)
	{
		_key = key;
	}

	public NotificationSetting Setting => NotificationSetting.DisabledForApplication;

	public void Update(TileNotification notification)
	{
		if (notification == null) throw new ArgumentNullException(nameof(notification));
		UpdateStore.Tiles.Add(_key, notification, _queue);
	}

	public void Clear() => UpdateStore.Tiles.Remove(_key);

	public void EnableNotificationQueue(bool enable) => _queue = enable;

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
	/// <summary>The newest update of an application (or secondary tile) that has not expired, or null.</summary>
	internal static TileNotification? LastUpdate(string? applicationId = null, string? secondaryTileId = null) =>
		UpdateStore.Tiles.Last(UpdateStore.KeyFor(applicationId, secondaryTileId));

	/// <summary>The unexpired updates kept for an application when its queue is enabled, oldest first.</summary>
	internal static IReadOnlyList<TileNotification> Queued(string? applicationId = null, string? secondaryTileId = null) =>
		UpdateStore.Tiles.All(UpdateStore.KeyFor(applicationId, secondaryTileId));

	public static TileUpdater CreateTileUpdaterForApplication() => new TileUpdater(UpdateStore.KeyFor(null, null));

	public static TileUpdater CreateTileUpdaterForApplication(string applicationId) =>
		new TileUpdater(UpdateStore.KeyFor(applicationId, null));

	public static TileUpdater CreateTileUpdaterForSecondaryTile(string tileId) =>
		new TileUpdater(UpdateStore.KeyFor(null, tileId));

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

/// <summary>
/// Badges have no counterpart on GTK desktops and nothing is rendered; the last update of each application (or
/// secondary tile) is stored for the internal <c>BadgeUpdateManager.LastUpdate</c>. Periodic updates are ignored.
/// </summary>
public sealed class BadgeUpdater
{
	readonly string _key;

	internal BadgeUpdater(string key)
	{
		_key = key;
	}

	public void Update(BadgeNotification notification)
	{
		if (notification == null) throw new ArgumentNullException(nameof(notification));
		UpdateStore.Badges.Set(_key, notification);
	}

	public void Clear() => UpdateStore.Badges.Remove(_key);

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
	/// <summary>The newest badge of an application (or secondary tile) that has not expired, or null.</summary>
	internal static BadgeNotification? LastUpdate(string? applicationId = null, string? secondaryTileId = null) =>
		UpdateStore.Badges.Last(UpdateStore.KeyFor(applicationId, secondaryTileId));

	public static BadgeUpdater CreateBadgeUpdaterForApplication() => new BadgeUpdater(UpdateStore.KeyFor(null, null));

	public static BadgeUpdater CreateBadgeUpdaterForApplication(string applicationId) =>
		new BadgeUpdater(UpdateStore.KeyFor(applicationId, null));

	public static BadgeUpdater CreateBadgeUpdaterForSecondaryTile(string tileId) =>
		new BadgeUpdater(UpdateStore.KeyFor(null, tileId));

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

/// <summary>The stored updates, shared by every updater of the same application or secondary tile.</summary>
static class UpdateStore
{
	const int QueueLimit = 5;

	public static readonly Store<TileNotification> Tiles = new Store<TileNotification>(
		n => n.ExpirationTime, n => n.Tag);

	public static readonly Store<BadgeNotification> Badges = new Store<BadgeNotification>(
		n => n.ExpirationTime, null);

	public static string KeyFor(string? applicationId, string? secondaryTileId) =>
		secondaryTileId != null ? "tile:" + secondaryTileId : "app:" + (applicationId ?? "");

	public sealed class Store<T>
		where T : class
	{
		readonly Dictionary<string, List<T>> _items = new Dictionary<string, List<T>>();
		readonly Func<T, DateTimeOffset?> _expiration;
		readonly Func<T, string>? _tag;

		public Store(Func<T, DateTimeOffset?> expiration, Func<T, string>? tag)
		{
			_expiration = expiration;
			_tag = tag;
		}

		public void Set(string key, T item) => Add(key, item, false);

		public void Add(string key, T item, bool queue)
		{
			lock (_items)
			{
				if (!queue || !_items.TryGetValue(key, out var list))
					_items[key] = list = new List<T>();
				var tag = _tag?.Invoke(item);
				if (!string.IsNullOrEmpty(tag))
					list.RemoveAll(i => _tag!(i) == tag);
				list.Add(item);
				if (list.Count > QueueLimit)
					list.RemoveAt(0);
			}
		}

		public void Remove(string key)
		{
			lock (_items)
				_items.Remove(key);
		}

		public IReadOnlyList<T> All(string key)
		{
			lock (_items)
				return _items.TryGetValue(key, out var list)
					? list.Where(i => _expiration(i) is not DateTimeOffset e || e > DateTimeOffset.Now).ToList()
					: new List<T>();
		}

		public T? Last(string key) => All(key).LastOrDefault();
	}
}
