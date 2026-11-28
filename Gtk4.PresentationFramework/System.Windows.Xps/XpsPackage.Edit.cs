using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace System.Windows.Xps.Packaging;

sealed partial class XpsPackage
{
	readonly List<Action> _pending = new List<Action>();

	/// <summary>Registers work that writes buffered content (open streams, writers) when the package closes.</summary>
	internal void OnClose(Action flush) => _pending.Add(flush);

	void FlushPending()
	{
		foreach (var action in _pending.ToList())
			action();
		_pending.Clear();
	}

	void RequireWrite()
	{
		if (!CanWrite)
			throw new InvalidOperationException("The XPS document was opened read-only.");
		if (_zip == null)
			throw new ObjectDisposedException(nameof(XpsPackage));
	}

	/// <summary>Creates or replaces <paramref name="partName"/> and records its content type.</summary>
	internal void PutPart(string partName, byte[] data, string contentType)
	{
		RequireWrite();
		string part = NormalizePart(partName);
		Replace(part.TrimStart('/'), data);
		SetContentType(part, contentType);
		IndexEntries();
	}

	void Replace(string entryName, byte[] data)
	{
		if (_entries.TryGetValue("/" + entryName, out var existing))
		{
			existing.Delete();
			_entries.Remove("/" + entryName);
		}
		var entry = _zip!.CreateEntry(entryName, CompressionLevel.Optimal);
		using (var s = entry.Open())
			s.Write(data, 0, data.Length);
	}

	void SetContentType(string part, string contentType)
	{
		XNamespace ns = XpsNames.ContentTypes;
		string entryName = _entries.Keys.FirstOrDefault(k => string.Equals(k.TrimStart('/'),
			XpsNames.ContentTypesEntry, StringComparison.OrdinalIgnoreCase))?.TrimStart('/')
			?? XpsNames.ContentTypesEntry;
		XDocument doc = _entries.ContainsKey("/" + entryName)
			? ReadXml("/" + entryName)
			: new XDocument(new XElement(ns + "Types"));
		var root = doc.Root!;
		foreach (var old in root.Elements(ns + "Override")
			.Where(e => string.Equals((string?)e.Attribute("PartName"), part, StringComparison.OrdinalIgnoreCase))
			.ToList())
			old.Remove();
		root.Add(new XElement(ns + "Override", new XAttribute("PartName", part),
			new XAttribute("ContentType", contentType)));
		Replace(entryName, Serialize(doc));
	}

	/// <summary>Adds a relationship of <paramref name="type"/> from <paramref name="sourcePart"/> to a part.</summary>
	internal void AddRelationship(string sourcePart, string type, string targetPart)
	{
		RequireWrite();
		string part = NormalizePart(sourcePart);
		int slash = part.LastIndexOf('/');
		string rels = part == "/"
			? XpsNames.RootRelationships
			: part.Substring(0, slash + 1) + "_rels/" + part.Substring(slash + 1) + ".rels";
		XNamespace ns = XpsNames.Relationships;
		XDocument doc = PartExists(rels) ? ReadXml(rels) : new XDocument(new XElement(ns + "Relationships"));
		string target = RelativeTarget(part, NormalizePart(targetPart));
		string id = "R" + Guid.NewGuid().ToString("N").Substring(0, 8);
		doc.Root!.Add(new XElement(ns + "Relationship", new XAttribute("Type", type),
			new XAttribute("Target", target), new XAttribute("Id", id)));
		PutPart(rels, Serialize(doc), XpsNames.RelationshipsType);
	}

	/// <summary>The target as a path relative to the folder of <paramref name="sourcePart"/>.</summary>
	internal static string RelativeTarget(string sourcePart, string targetPart)
	{
		if (sourcePart == "/")
			return targetPart;
		var from = sourcePart.Substring(0, sourcePart.LastIndexOf('/')).Split(new[] { '/' },
			StringSplitOptions.RemoveEmptyEntries);
		var to = targetPart.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
		int common = 0;
		while (common < from.Length && common < to.Length - 1
			&& string.Equals(from[common], to[common], StringComparison.OrdinalIgnoreCase))
			common++;
		var parts = Enumerable.Repeat("..", from.Length - common).Concat(to.Skip(common));
		return string.Join("/", parts);
	}

	/// <summary>A part name not yet in the package: <c>{folder}/{prefix}{n}{extension}</c>.</summary>
	internal string UniquePart(string folder, string prefix, string extension)
	{
		for (int n = 1; ; n++)
		{
			string name = NormalizePart(folder + "/" + prefix + n + extension);
			if (!PartExists(name))
				return name;
		}
	}

	/// <summary>
	/// A writable stream for a part: the existing bytes preloaded and the position at 0, as in WPF; the part is
	/// written back on flush or close when its bytes changed (or when it is new).
	/// </summary>
	internal Stream OpenPartStream(string partName, string contentType, bool write)
	{
		bool exists = PartExists(partName);
		byte[] initial = exists ? ReadPart(partName) : Array.Empty<byte>();
		if (!write)
			return new MemoryStream(initial, false);
		RequireWrite();
		var stream = new PartStream(this, NormalizePart(partName), contentType, exists ? initial : null);
		stream.Write(initial, 0, initial.Length);
		stream.Position = 0;
		return stream;
	}

	/// <summary>A memory stream that stores its content in the package when flushed, disposed or on close.</summary>
	sealed class PartStream : MemoryStream
	{
		readonly XpsPackage _package;
		readonly string _part;
		readonly string _contentType;
		readonly byte[]? _initial;
		bool _closed;

		internal PartStream(XpsPackage package, string part, string contentType, byte[]? initial)
		{
			_package = package;
			_part = part;
			_contentType = contentType;
			_initial = initial;
			package.OnClose(Store);
		}

		void Store()
		{
			if (_closed || _package.IsDisposed)
				return;
			byte[] data = ToArray();
			if (_initial != null && _initial.SequenceEqual(data))
				return;
			_package.PutPart(_part, data, _contentType);
		}

		public override void Flush()
		{
			base.Flush();
			Store();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing && !_closed)
			{
				Store();
				_closed = true;
			}
			base.Dispose(disposing);
		}
	}
}
