using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.Data.Xml.Dom;
using Windows.Foundation;
using Windows.Storage;
using Windows.UI.Notifications;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>Document type nodes, JsonError, library folders, the change tracker, tile and badge stores.</summary>
public sealed class ServicesDataStorageTests
{
	const string WithDtd = "<!DOCTYPE note [<!ENTITY writer \"Donald\"><!NOTATION gif SYSTEM \"viewer.exe\">"
		+ "<!ENTITY logo SYSTEM \"logo.gif\" NDATA gif>]><note>&writer;</note>";

	[Fact]
	public void A_document_type_is_an_error_unless_dtds_are_allowed()
	{
		var document = new XmlDocument();
		Assert.ThrowsAny<Exception>(() => document.LoadXml(WithDtd));
		Assert.Null(document.Doctype);
		Assert.Null(new XmlDocument().Doctype);
	}

	[Fact]
	public void The_document_type_exposes_entities_and_notations()
	{
		var document = new XmlDocument();
		document.LoadXml(WithDtd, new XmlLoadSettings { ProhibitDtd = false });
		var doctype = document.Doctype;
		Assert.NotNull(doctype);
		Assert.Equal("note", doctype.Name);
		Assert.Equal(NodeType.DocumentTypeNode, doctype.NodeType);
		Assert.Same(doctype, document.FirstChild);
		Assert.Equal("Donald", document.DocumentElement.InnerText);

		Assert.Equal(2u, doctype.Entities.Length);
		var writer = Assert.IsType<DtdEntity>(doctype.Entities.GetNamedItem("writer"));
		Assert.Equal(NodeType.EntityNode, writer.NodeType);
		Assert.Null(writer.SystemId);
		var logo = Assert.IsType<DtdEntity>(doctype.Entities.GetNamedItem("logo"));
		Assert.Equal("logo.gif", logo.SystemId);
		Assert.Equal("gif", logo.NotationName);

		var notation = Assert.IsType<DtdNotation>(Assert.Single(doctype.Notations));
		Assert.Equal(NodeType.NotationNode, notation.NodeType);
		Assert.Equal("gif", notation.NodeName);
		Assert.Equal("viewer.exe", notation.SystemId);
		Assert.Null(notation.PublicId);
	}

	[Fact]
	public void Entity_references_and_the_implementation_exist()
	{
		var document = new XmlDocument();
		var reference = document.CreateEntityReference("amp");
		Assert.Equal(NodeType.EntityReferenceNode, reference.NodeType);
		Assert.Equal("amp", reference.NodeName);
		Assert.True(document.Implementation.HasFeature("XML", "1.0"));
		Assert.False(document.Implementation.HasFeature("NoSuchFeature", "9.9"));
	}

	[Fact]
	public void Json_errors_map_their_hresults()
	{
		var invalid = Assert.ThrowsAny<ArgumentException>(() => JsonObject.Parse("{"));
		Assert.Equal(JsonErrorStatus.InvalidJsonString, JsonError.GetJsonStatus(invalid.HResult));
		var number = Assert.ThrowsAny<ArgumentException>(() => JsonValue.Parse("1e999"));
		Assert.Equal(JsonErrorStatus.InvalidJsonNumber, JsonError.GetJsonStatus(number.HResult));
		foreach (var bad in new[] { "1e", "1.", "[-x]", "01" })
			Assert.Equal(JsonErrorStatus.InvalidJsonString,
				JsonError.GetJsonStatus(Assert.ThrowsAny<ArgumentException>(() => JsonValue.Parse(bad)).HResult));
		var missing = Assert.ThrowsAny<Exception>(() => JsonObject.Parse("{}").GetNamedString("a"));
		Assert.Equal(JsonErrorStatus.JsonValueNotFound, JsonError.GetJsonStatus(missing.HResult));
		Assert.Equal(JsonErrorStatus.Unknown, JsonError.GetJsonStatus(0));
		Assert.Equal(JsonErrorStatus.InvalidJsonString, JsonError.GetJsonStatus(unchecked((int)0x83750007)));
	}

	[Fact]
	public async Task A_library_adds_and_removes_picked_folders()
	{
		var library = await StorageLibrary.GetLibraryAsync(KnownLibraryId.Pictures);
		Assert.Same(library, await StorageLibrary.GetLibraryAsync(KnownLibraryId.Pictures));
		var temp = Directory.CreateTempSubdirectory("w3lib");
		try
		{
			StorageFolder? next = new StorageFolder(temp.FullName);
			StorageLibrary.FolderRequester = () => Async(next);
			var changes = 0;
			var vector = 0;
			library.DefinitionChanged += (s, e) => changes++;
			library.Folders.VectorChanged += (s, e) => vector++;
			var before = library.Folders.Count;

			var added = await library.RequestAddFolderAsync();
			Assert.Equal(temp.FullName, added.Path);
			Assert.Equal(before + 1, library.Folders.Count);
			Assert.Contains(library.Folders, f => f.Path == temp.FullName);
			Assert.Equal(1, changes);
			Assert.Equal(1, vector);

			Assert.Null(await library.RequestAddFolderAsync());
			Assert.Equal(1, changes);

			next = null;
			Assert.Null(await library.RequestAddFolderAsync());

			Assert.False(await library.RequestRemoveFolderAsync(library.SaveFolder));
			Assert.True(await library.RequestRemoveFolderAsync(added));
			Assert.False(await library.RequestRemoveFolderAsync(added));
			Assert.Equal(before, library.Folders.Count);
			Assert.Equal(2, changes);
			Assert.Throws<NotSupportedException>(() => library.Folders.Add(added));
			Assert.False(await library.AreFolderSuggestionsAvailableAsync());
		}
		finally
		{
			StorageLibrary.FolderRequester = null;
			temp.Delete(true);
		}
	}

	static IAsyncOperation<StorageFolder> Async(StorageFolder? folder) =>
		Task.FromResult(folder!).AsAsyncOperation();

	[Fact]
	public async Task The_change_tracker_records_only_while_enabled_and_batches_are_accepted()
	{
		var library = await StorageLibrary.GetLibraryAsync(KnownLibraryId.Documents);
		var tracker = library.ChangeTracker;
		tracker.Reset();
		tracker.Record(StorageLibraryChangeType.Created, "ignored");
		var reader = tracker.GetChangeReader();
		Assert.Empty(await reader.ReadBatchAsync());
		Assert.Equal(0ul, reader.GetLastChangeId());

		tracker.Enable(new StorageLibraryChangeTrackerOptions { TrackChangeDetails = true });
		tracker.Record(StorageLibraryChangeType.MovedOrRenamed, "b.txt", "a.txt");
		var batch = await reader.ReadBatchAsync();
		var change = Assert.Single(batch);
		Assert.Equal(StorageLibraryChangeType.MovedOrRenamed, change.ChangeType);
		Assert.Equal("a.txt", change.PreviousPath);
		Assert.Equal(1ul, reader.GetLastChangeId());
		await reader.AcceptChangesAsync();
		Assert.Empty(await reader.ReadBatchAsync());

		tracker.Disable();
		tracker.Record(StorageLibraryChangeType.Created, "later");
		Assert.Empty(await reader.ReadBatchAsync());
		Assert.Equal(ulong.MaxValue, StorageLibraryLastChangeId.Unknown);
	}

	static TileNotification Tile(string tag = "")
	{
		var xml = new XmlDocument();
		xml.LoadXml("<tile><visual><binding template=\"TileSmall\"/></visual></tile>");
		return new TileNotification(xml) { Tag = tag };
	}

	[Fact]
	public void The_last_tile_update_is_stored_per_application()
	{
		var updater = TileUpdateManager.CreateTileUpdaterForApplication("w3.tiles");
		updater.Clear();
		Assert.Null(TileUpdateManager.LastUpdate("w3.tiles"));
		var first = Tile();
		updater.Update(first);
		var second = Tile();
		TileUpdateManager.CreateTileUpdaterForApplication("w3.tiles").Update(second);
		Assert.Same(second, TileUpdateManager.LastUpdate("w3.tiles"));
		Assert.Single(TileUpdateManager.Queued("w3.tiles"));
		Assert.Null(TileUpdateManager.LastUpdate("w3.other"));
		Assert.Null(TileUpdateManager.LastUpdate("w3.tiles", "secondary"));
		updater.Clear();
		Assert.Null(TileUpdateManager.LastUpdate("w3.tiles"));
	}

	[Fact]
	public void The_tile_queue_keeps_five_and_a_tag_replaces()
	{
		var updater = TileUpdateManager.CreateTileUpdaterForApplication("w3.queue");
		updater.Clear();
		updater.EnableNotificationQueue(true);
		for (var i = 0; i < 7; i++)
			updater.Update(Tile("t" + i));
		Assert.Equal(new[] { "t2", "t3", "t4", "t5", "t6" }, TileUpdateManager.Queued("w3.queue").Select(n => n.Tag));
		updater.Update(Tile("t3"));
		Assert.Equal(new[] { "t2", "t4", "t5", "t6", "t3" }, TileUpdateManager.Queued("w3.queue").Select(n => n.Tag));
		updater.Clear();
	}

	[Fact]
	public void An_expired_tile_and_the_secondary_tile_updaters()
	{
		var updater = TileUpdateManager.CreateTileUpdaterForSecondaryTile("w3.sec");
		updater.Clear();
		var expired = Tile();
		expired.ExpirationTime = DateTimeOffset.Now.AddMinutes(-1);
		updater.Update(expired);
		Assert.Null(TileUpdateManager.LastUpdate(secondaryTileId: "w3.sec"));
		var live = Tile();
		live.ExpirationTime = DateTimeOffset.Now.AddMinutes(5);
		updater.Update(live);
		Assert.Same(live, TileUpdateManager.LastUpdate(secondaryTileId: "w3.sec"));
		updater.Clear();
	}

	[Fact]
	public void The_last_badge_is_stored_per_application()
	{
		var updater = BadgeUpdateManager.CreateBadgeUpdaterForApplication("w3.badge");
		updater.Clear();
		var xml = BadgeUpdateManager.GetTemplateContent(BadgeTemplateType.BadgeNumber);
		var badge = new BadgeNotification(xml);
		updater.Update(badge);
		Assert.Same(badge, BadgeUpdateManager.LastUpdate("w3.badge"));
		Assert.Null(BadgeUpdateManager.LastUpdate("w3.badge", "secondary"));
		updater.Clear();
		Assert.Null(BadgeUpdateManager.LastUpdate("w3.badge"));
		Assert.Throws<ArgumentNullException>(() => updater.Update(null!));
	}
}
