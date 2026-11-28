using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Printing;
using System.Xml;
using System.Xml.Linq;

namespace System.Windows.Xps.Packaging;

/// <summary>Relationship and content types of the XPS parts the package API reads and writes.</summary>
static class XpsParts
{
	internal const string StoryFragmentsRelationship = "http://schemas.microsoft.com/xps/2005/06/storyfragments";
	internal const string DocumentStructureRelationship = "http://schemas.microsoft.com/xps/2005/06/documentstructure";
	internal const string PrintTicketRelationship = "http://schemas.microsoft.com/xps/2005/06/printticket";
	internal const string PrintTicketType = "application/vnd.ms-printing.printticket+xml";
	internal const string DefaultSequencePart = "/FixedDocumentSequence.fdseq";

	/// <summary>The print ticket of <paramref name="part"/>, or null.</summary>
	internal static PrintTicket? ReadTicket(XpsPackage package, string part)
	{
		var rel = package.Relationships(part).FirstOrDefault(r => r.Type == PrintTicketRelationship);
		if (rel == null || !package.PartExists(rel.Target))
			return null;
		using (var ms = new MemoryStream(package.ReadPart(rel.Target)))
			return new PrintTicket(ms);
	}

	/// <summary>Stores <paramref name="ticket"/> as a part related to <paramref name="part"/>.</summary>
	internal static void WriteTicket(XpsPackage package, string part, PrintTicket? ticket)
	{
		if (ticket == null)
			return;
		string target = package.UniquePart("/Metadata", "PrintTicket", ".xml");
		using (var ms = ticket.GetXmlStream())
			package.PutPart(target, ms.ToArray(), PrintTicketType);
		package.AddRelationship(part, PrintTicketRelationship, target);
	}

	internal static void AddEmpty(XpsPackage package, string part, string contentType) =>
		package.PutPart(part, Array.Empty<byte>(), contentType);
}

/// <summary>A fixed page, as reader or writer.</summary>
sealed class XpsFixedPageNode : IXpsFixedPageReader, IXpsFixedPageWriter
{
	readonly XpsPackage _package;
	readonly string _part;
	readonly int _document;
	MemoryStream? _buffer;
	XmlWriter? _writer;
	PrintTicket? _newTicket;
	bool _committed;

	internal XpsFixedPageNode(XpsPackage package, string part, int document, int number, bool writing)
	{
		_package = package;
		_part = part;
		_document = document;
		PageNumber = number;
		if (writing)
			package.OnClose(Commit);
	}

	public Uri Uri => new Uri(_part, UriKind.Relative);

	public int PageNumber { get; }

	public IList<string> LinkTargetStream { get; } = new List<string>();

	public PrintTicket? PrintTicket
	{
		get => XpsParts.ReadTicket(_package, _part);
		set => _newTicket = value?.Clone();
	}

	public XmlReader XmlReader => XmlReader.Create(new MemoryStream(_package.ReadPart(_part)));

	public XmlWriter XmlWriter
	{
		get
		{
			if (_writer == null)
			{
				_buffer = new MemoryStream();
				_writer = System.Xml.XmlWriter.Create(_buffer, new XmlWriterSettings
				{
					Encoding = new System.Text.UTF8Encoding(false),
					ConformanceLevel = ConformanceLevel.Document,
				});
			}
			return _writer;
		}
	}

	IEnumerable<XpsResource> Resources() => _package.Relationships(_part)
		.Where(r => r.Type == XpsNames.RequiredResource && _package.PartExists(r.Target))
		.Select(r => XpsResource.Create(_package, r.Target)).ToList();

	public ICollection<XpsFont> Fonts => Resources().OfType<XpsFont>().ToList();

	public ICollection<XpsColorContext> ColorContexts => Resources().OfType<XpsColorContext>().ToList();

	public ICollection<XpsResourceDictionary> ResourceDictionaries =>
		Resources().OfType<XpsResourceDictionary>().ToList();

	public ICollection<XpsImage> Images => Resources().OfType<XpsImage>().ToList();

	public XpsStructure? StoryFragment
	{
		get
		{
			var rel = _package.Relationships(_part).FirstOrDefault(r => r.Type == XpsParts.StoryFragmentsRelationship);
			return rel != null && _package.PartExists(rel.Target)
				? (XpsStructure)XpsResource.Create(_package, rel.Target) : null;
		}
	}

	public XpsStructure AddStoryFragment()
	{
		if (StoryFragment != null)
			throw new InvalidOperationException("The page already has a story fragment.");
		string part = _package.UniquePart("/Documents/" + _document + "/Structure/Fragments", string.Empty, ".frag");
		// Prefer the page number as the file name, as WPF does.
		string preferred = XpsPackage.NormalizePart("/Documents/" + _document + "/Structure/Fragments/"
			+ PageNumber + ".frag");
		if (!_package.PartExists(preferred))
			part = preferred;
		XpsParts.AddEmpty(_package, part, XpsStructure.StoryFragmentsType);
		_package.AddRelationship(_part, XpsParts.StoryFragmentsRelationship, part);
		return (XpsStructure)XpsResource.Create(_package, part);
	}

	XpsResource Get(Uri uri)
	{
		string part = XpsPackage.ResolveTarget(_part, uri.OriginalString);
		if (!_package.PartExists(part))
			throw new FileNotFoundException("The package has no part " + part + ".", part);
		return XpsResource.Create(_package, part);
	}

	public XpsResource GetResource(Uri resourceUri) => Get(resourceUri);

	public XpsFont GetFont(Uri uri) => (XpsFont)Get(uri);

	public XpsColorContext GetColorContext(Uri uri) => (XpsColorContext)Get(uri);

	public XpsResourceDictionary GetResourceDictionary(Uri uri) => (XpsResourceDictionary)Get(uri);

	public XpsImage GetImage(Uri uri) => (XpsImage)Get(uri);

	XpsResource Add(string part, string contentType)
	{
		if (!_package.PartExists(part))
			XpsParts.AddEmpty(_package, part, contentType);
		_package.AddRelationship(_part, XpsNames.RequiredResource, part);
		return XpsResource.Create(_package, part);
	}

	public XpsResource AddResource(Type resourceType, Uri resourceUri)
	{
		if (resourceType == null) throw new ArgumentNullException(nameof(resourceType));
		if (resourceUri == null) throw new ArgumentNullException(nameof(resourceUri));
		string part = XpsPackage.ResolveTarget(_part, resourceUri.OriginalString);
		string type = _package.PartExists(part) ? _package.ContentTypeOf(part)
			: resourceType == typeof(XpsFont) ? XpsFont.ObfuscatedType
			: resourceType == typeof(XpsImage) ? "image/png"
			: resourceType == typeof(XpsColorContext) ? XpsColorContext.ContentType
			: resourceType == typeof(XpsResourceDictionary) ? XpsResourceDictionary.ContentType
			: "application/octet-stream";
		return Add(part, type);
	}

	public XpsFont AddFont() => AddFont(true);

	public XpsFont AddFont(bool obfuscate) => AddFont(obfuscate, false);

	public XpsFont AddFont(bool obfuscate, bool addRestrictedRelationship)
	{
		// The XPS specification names an obfuscated font after the GUID that obfuscates it.
		string part = obfuscate
			? XpsPackage.NormalizePart("/Resources/" + Guid.NewGuid().ToString("D").ToUpperInvariant() + ".odttf")
			: _package.UniquePart("/Resources/Fonts", "font", ".ttf");
		return (XpsFont)Add(part, obfuscate ? XpsFont.ObfuscatedType : XpsFont.OpenTypeType);
	}

	public XpsColorContext AddColorContext() => (XpsColorContext)Add(
		_package.UniquePart("/Resources/ColorContexts", "profile", ".icc"), XpsColorContext.ContentType);

	public XpsResourceDictionary AddResourceDictionary() => (XpsResourceDictionary)Add(
		_package.UniquePart("/Resources/Dictionaries", "dictionary", ".dict"), XpsResourceDictionary.ContentType);

	public XpsImage AddImage(string mimeType)
	{
		if (mimeType == null) throw new ArgumentNullException(nameof(mimeType));
		string extension = mimeType.ToLowerInvariant() switch
		{
			"image/png" => ".png",
			"image/jpeg" => ".jpg",
			"image/tiff" => ".tiff",
			"image/vnd.ms-photo" => ".wdp",
			_ => throw new ArgumentException("The image type " + mimeType + " is not supported.", nameof(mimeType)),
		};
		return (XpsImage)Add(_package.UniquePart("/Resources/Images", "image", extension), mimeType);
	}

	public XpsImage AddImage(XpsImageType imageType) => AddImage(imageType switch
	{
		XpsImageType.PngImageType => "image/png",
		XpsImageType.JpegImageType => "image/jpeg",
		XpsImageType.TiffImageType => "image/tiff",
		XpsImageType.WdpImageType => "image/vnd.ms-photo",
		_ => throw new ArgumentOutOfRangeException(nameof(imageType)),
	});

	public void Commit()
	{
		if (_committed)
			return;
		_committed = true;
		if (_writer != null)
		{
			_writer.Flush();
			_package.PutPart(_part, _buffer!.ToArray(), XpsNames.PageType);
		}
		XpsParts.WriteTicket(_package, _part, _newTicket);
	}
}

/// <summary>A fixed document, as reader or writer.</summary>
sealed class XpsFixedDocumentNode : IXpsFixedDocumentReader, IXpsFixedDocumentWriter
{
	readonly XpsPackage _package;
	readonly string _part;
	readonly List<string> _written = new List<string>();
	PrintTicket? _newTicket;
	bool _committed;

	internal XpsFixedDocumentNode(XpsPackage package, string part, int number, bool writing)
	{
		_package = package;
		_part = part;
		DocumentNumber = number;
		if (writing)
			package.OnClose(Commit);
	}

	public Uri Uri => new Uri(_part, UriKind.Relative);

	public int DocumentNumber { get; }

	public PrintTicket? PrintTicket
	{
		get => XpsParts.ReadTicket(_package, _part);
		set => _newTicket = value?.Clone();
	}

	public ReadOnlyCollection<IXpsFixedPageReader> FixedPages
	{
		get
		{
			var pages = new List<IXpsFixedPageReader>();
			XNamespace ns = XpsNames.Markup;
			foreach (var e in _package.ReadXml(_part).Root!.Elements(ns + "PageContent"))
			{
				string part = XpsPackage.ResolveTarget(_part, (string?)e.Attribute("Source") ?? string.Empty);
				pages.Add(new XpsFixedPageNode(_package, part, DocumentNumber, pages.Count + 1, false));
			}
			return new ReadOnlyCollection<IXpsFixedPageReader>(pages);
		}
	}

	public IXpsFixedPageReader? GetFixedPage(Uri pageUri) =>
		FixedPages.FirstOrDefault(p => p.Uri.OriginalString.Equals(pageUri.OriginalString,
			StringComparison.OrdinalIgnoreCase));

	public XpsStructure? DocumentStructure
	{
		get
		{
			var rel = _package.Relationships(_part)
				.FirstOrDefault(r => r.Type == XpsParts.DocumentStructureRelationship);
			return rel != null && _package.PartExists(rel.Target)
				? (XpsStructure)XpsResource.Create(_package, rel.Target) : null;
		}
	}

	public XpsStructure AddDocumentStructure()
	{
		if (DocumentStructure != null)
			throw new InvalidOperationException("The document already has a document structure.");
		string part = _package.UniquePart("/Documents/" + DocumentNumber + "/Structure", "DocStructure", ".struct");
		XpsParts.AddEmpty(_package, part, XpsStructure.DocumentStructureType);
		_package.AddRelationship(_part, XpsParts.DocumentStructureRelationship, part);
		return (XpsStructure)XpsResource.Create(_package, part);
	}

	public IXpsFixedPageWriter AddFixedPage()
	{
		string part = _package.UniquePart("/Documents/" + DocumentNumber + "/Pages", string.Empty, ".fpage");
		XpsParts.AddEmpty(_package, part, XpsNames.PageType);
		_written.Add(part);
		return new XpsFixedPageNode(_package, part, DocumentNumber, _written.Count, true);
	}

	public void Commit()
	{
		if (_committed)
			return;
		_committed = true;
		XNamespace ns = XpsNames.Markup;
		var root = new XElement(ns + "FixedDocument");
		foreach (string page in _written)
			root.Add(new XElement(ns + "PageContent",
				new XAttribute("Source", XpsPackage.RelativeTarget(_part, page))));
		_package.PutPart(_part, XpsPackage.Serialize(new XDocument(root)), XpsNames.DocumentType);
		XpsParts.WriteTicket(_package, _part, _newTicket);
	}
}

/// <summary>The fixed document sequence, as reader or writer.</summary>
sealed class XpsFixedDocumentSequenceNode : IXpsFixedDocumentSequenceReader, IXpsFixedDocumentSequenceWriter
{
	readonly XpsPackage _package;
	readonly string _part;
	readonly List<XpsFixedDocumentNode> _written = new List<XpsFixedDocumentNode>();
	PrintTicket? _newTicket;
	bool _committed;

	internal XpsFixedDocumentSequenceNode(XpsPackage package, string part, bool writing)
	{
		_package = package;
		_part = part;
		if (writing)
			package.OnClose(Commit);
	}

	public Uri Uri => new Uri(_part, UriKind.Relative);

	public PrintTicket? PrintTicket
	{
		get => XpsParts.ReadTicket(_package, _part);
		set => _newTicket = value?.Clone();
	}

	public ReadOnlyCollection<IXpsFixedDocumentReader> FixedDocuments
	{
		get
		{
			var documents = new List<IXpsFixedDocumentReader>();
			XNamespace ns = XpsNames.Markup;
			foreach (var e in _package.ReadXml(_part).Root!.Elements(ns + "DocumentReference"))
			{
				string part = XpsPackage.ResolveTarget(_part, (string?)e.Attribute("Source") ?? string.Empty);
				documents.Add(new XpsFixedDocumentNode(_package, part, documents.Count + 1, false));
			}
			return new ReadOnlyCollection<IXpsFixedDocumentReader>(documents);
		}
	}

	public IXpsFixedDocumentReader? GetFixedDocument(Uri documentSource) =>
		FixedDocuments.FirstOrDefault(d => d.Uri.OriginalString.Equals(documentSource.OriginalString,
			StringComparison.OrdinalIgnoreCase));

	public IXpsFixedDocumentWriter AddFixedDocument()
	{
		int number = _written.Count + 1;
		string part = XpsPackage.NormalizePart("/Documents/" + number + "/FixedDocument.fdoc");
		XpsParts.AddEmpty(_package, part, XpsNames.DocumentType);
		var document = new XpsFixedDocumentNode(_package, part, number, true);
		_written.Add(document);
		return document;
	}

	public void Commit()
	{
		if (_committed)
			return;
		_committed = true;
		XNamespace ns = XpsNames.Markup;
		var root = new XElement(ns + "FixedDocumentSequence");
		foreach (var document in _written)
			root.Add(new XElement(ns + "DocumentReference",
				new XAttribute("Source", XpsPackage.RelativeTarget(_part, document.Uri.OriginalString))));
		_package.PutPart(_part, XpsPackage.Serialize(new XDocument(root)), XpsNames.SequenceType);
		XpsParts.WriteTicket(_package, _part, _newTicket);
	}
}
