using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Printing;
using System.Xml;

namespace System.Windows.Xps.Packaging;

/// <summary>The format of an image or thumbnail part.</summary>
public enum XpsImageType
{
	PngImageType,
	JpegImageType,
	TiffImageType,
	WdpImageType,
}

/// <summary>The base of the parts of an XPS package that have a URI.</summary>
public class XpsPartBase
{
	/// <summary>Gets or sets the part name, such as <c>/Documents/1/Structure/Fragments/1.frag</c>.</summary>
	public Uri Uri { get; set; } = null!;

	internal XpsPartBase() { }
}

/// <summary>A part of an XPS package that a page, document or sequence uses: a font, an image, a structure.</summary>
public class XpsResource : XpsPartBase, IDisposable
{
	readonly XpsPackage _package;
	readonly string _part;
	readonly string _contentType;
	readonly List<Stream> _streams = new List<Stream>();

	internal XpsResource(XpsPackage package, string part, string contentType)
	{
		_package = package;
		_part = part;
		_contentType = contentType;
		Uri = new Uri(part, UriKind.Relative);
	}

	/// <summary>The URI of <paramref name="inUri"/> relative to this resource.</summary>
	public Uri RelativeUri(Uri inUri)
	{
		if (inUri == null) throw new ArgumentNullException(nameof(inUri));
		string target = XpsPackage.ResolveTarget("/", inUri.IsAbsoluteUri ? inUri.AbsolutePath : inUri.OriginalString);
		return new Uri(XpsPackage.RelativeTarget(_part, target), UriKind.Relative);
	}

	internal string Part => _part;

	/// <summary>
	/// A stream over the part. In a package opened for writing the stream is writable and its content is stored in
	/// the package when it is flushed or disposed, or when the document closes; otherwise it is a read-only copy.
	/// </summary>
	/// <exception cref="ObjectDisposedException">The document is closed.</exception>
	public Stream GetStream()
	{
		if (_package.IsDisposed)
			throw new ObjectDisposedException(nameof(XpsResource));
		var stream = _package.OpenPartStream(_part, _contentType, _package.CanWrite);
		_streams.Add(stream);
		return stream;
	}

	/// <summary>Stores what was written to the streams of this resource in the package.</summary>
	public void Commit()
	{
		foreach (var stream in _streams)
			if (stream.CanWrite)
				stream.Flush();
	}

	/// <inheritdoc/>
	void IDisposable.Dispose()
	{
		if (!_package.IsDisposed)
			Commit();
		GC.SuppressFinalize(this);
	}

	internal static XpsResource Create(XpsPackage package, string part)
	{
		string type = package.ContentTypeOf(part);
		if (type == XpsFont.ObfuscatedType || type == XpsFont.OpenTypeType)
			return new XpsFont(package, part, type);
		if (type.StartsWith("image/", StringComparison.Ordinal))
			return new XpsImage(package, part, type);
		if (type == XpsColorContext.ContentType)
			return new XpsColorContext(package, part, type);
		if (type == XpsResourceDictionary.ContentType)
			return new XpsResourceDictionary(package, part, type);
		if (type == XpsStructure.StoryFragmentsType || type == XpsStructure.DocumentStructureType)
			return new XpsStructure(package, part, type);
		return new XpsResource(package, part, type);
	}
}

/// <summary>A font part.</summary>
public class XpsFont : XpsResource
{
	internal const string ObfuscatedType = "application/vnd.ms-package.obfuscated-opentype";
	internal const string OpenTypeType = "application/vnd.ms-opentype";

	internal XpsFont(XpsPackage package, string part, string contentType) : base(package, part, contentType)
	{
		IsObfuscated = contentType == ObfuscatedType;
	}

	/// <summary>Whether the font data is obfuscated.</summary>
	public bool IsObfuscated { get; }

	/// <summary>
	/// Whether the font may be used only in the document (restricted embedding); not tracked, so false.
	/// </summary>
	public bool IsRestricted => false;

	/// <summary>
	/// Obfuscates (or, being its own inverse, deobfuscates) <paramref name="fontData"/> in place: XORs its first 32
	/// bytes with the key made of <paramref name="guid"/>, as the XPS specification defines.
	/// </summary>
	public static void ObfuscateFontData(byte[] fontData, Guid guid)
	{
		if (fontData == null) throw new ArgumentNullException(nameof(fontData));
		XpsFontNames.Xor(fontData, guid.ToString("N"));
	}
}

/// <summary>An image part.</summary>
public class XpsImage : XpsResource
{
	internal XpsImage(XpsPackage package, string part, string contentType) : base(package, part, contentType)
	{
	}
}

/// <summary>An ICC colour profile part.</summary>
public class XpsColorContext : XpsResource
{
	internal const string ContentType = "application/vnd.ms-color.iccprofile";

	internal XpsColorContext(XpsPackage package, string part, string contentType) : base(package, part, contentType)
	{
	}
}

/// <summary>A resource dictionary part.</summary>
public class XpsResourceDictionary : XpsResource
{
	internal const string ContentType = "application/vnd.ms-package.xps-resourcedictionary+xml";

	internal XpsResourceDictionary(XpsPackage package, string part, string contentType)
		: base(package, part, contentType)
	{
	}
}

/// <summary>A document structure or story fragments part.</summary>
public class XpsStructure : XpsResource
{
	internal const string StoryFragmentsType = "application/vnd.ms-package.xps-storyfragments+xml";
	internal const string DocumentStructureType = "application/vnd.ms-package.xps-documentstructure+xml";

	internal XpsStructure(XpsPackage package, string part, string contentType) : base(package, part, contentType)
	{
	}
}

/// <summary>An owner of a story fragments part: a fixed page.</summary>
public interface IStoryFragmentProvider
{
	/// <summary>Adds an empty story fragments part to the page.</summary>
	/// <exception cref="InvalidOperationException">The page already has one.</exception>
	XpsStructure AddStoryFragment();
}

/// <summary>An owner of a document structure part: a fixed document.</summary>
public interface IDocumentStructureProvider
{
	/// <summary>Adds an empty document structure part to the document.</summary>
	/// <exception cref="InvalidOperationException">The document already has one.</exception>
	XpsStructure AddDocumentStructure();
}

/// <summary>Reads a fixed page of an XPS package.</summary>
public interface IXpsFixedPageReader : IStoryFragmentProvider
{
	/// <summary>The resource at <paramref name="resourceUri"/>.</summary>
	XpsResource GetResource(Uri resourceUri);

	/// <summary>The font at <paramref name="uri"/>.</summary>
	XpsFont GetFont(Uri uri);

	/// <summary>The colour context at <paramref name="uri"/>.</summary>
	XpsColorContext GetColorContext(Uri uri);

	/// <summary>The resource dictionary at <paramref name="uri"/>.</summary>
	XpsResourceDictionary GetResourceDictionary(Uri uri);

	/// <summary>The image at <paramref name="uri"/>.</summary>
	XpsImage GetImage(Uri uri);

	/// <summary>The print ticket of the page, or null when it has none.</summary>
	PrintTicket? PrintTicket { get; }

	/// <summary>The part name of the page.</summary>
	Uri Uri { get; }

	/// <summary>A reader over the page markup.</summary>
	XmlReader XmlReader { get; }

	/// <summary>The one-based number of the page in its document.</summary>
	int PageNumber { get; }

	/// <summary>The fonts the page uses.</summary>
	ICollection<XpsFont> Fonts { get; }

	/// <summary>The colour contexts the page uses.</summary>
	ICollection<XpsColorContext> ColorContexts { get; }

	/// <summary>The resource dictionaries the page uses.</summary>
	ICollection<XpsResourceDictionary> ResourceDictionaries { get; }

	/// <summary>The images the page uses.</summary>
	ICollection<XpsImage> Images { get; }

	/// <summary>The story fragments of the page, or null.</summary>
	XpsStructure? StoryFragment { get; }
}

/// <summary>Writes a fixed page of an XPS package.</summary>
public interface IXpsFixedPageWriter : IStoryFragmentProvider
{
	/// <summary>Adds a resource of <paramref name="resourceType"/> at <paramref name="resourceUri"/>.</summary>
	XpsResource AddResource(Type resourceType, Uri resourceUri);

	/// <summary>Adds an obfuscated font part.</summary>
	XpsFont AddFont();

	/// <summary>Adds a font part.</summary>
	XpsFont AddFont(bool obfuscate);

	/// <summary>Adds a font part; restricted embedding is not tracked.</summary>
	XpsFont AddFont(bool obfuscate, bool addRestrictedRelationship);

	/// <summary>Adds an empty colour context part.</summary>
	XpsColorContext AddColorContext();

	/// <summary>Adds an empty resource dictionary part.</summary>
	XpsResourceDictionary AddResourceDictionary();

	/// <summary>Adds an image part of <paramref name="mimeType"/>.</summary>
	XpsImage AddImage(string mimeType);

	/// <summary>Adds an image part of <paramref name="imageType"/>.</summary>
	XpsImage AddImage(XpsImageType imageType);

	/// <summary>Stores the page and its resources in the package.</summary>
	void Commit();

	/// <summary>Sets the print ticket of the page.</summary>
	PrintTicket PrintTicket { set; }

	/// <summary>The part name of the page.</summary>
	Uri Uri { get; }

	/// <summary>A writer for the page markup, which must be the whole <c>FixedPage</c> element.</summary>
	XmlWriter XmlWriter { get; }

	/// <summary>The one-based number of the page in its document.</summary>
	int PageNumber { get; }

	/// <summary>The link targets of the page; collected for the caller, not written.</summary>
	IList<string> LinkTargetStream { get; }
}

/// <summary>Reads a fixed document of an XPS package.</summary>
public interface IXpsFixedDocumentReader : IDocumentStructureProvider
{
	/// <summary>The one-based number of the document in its sequence.</summary>
	int DocumentNumber { get; }

	/// <summary>The page at <paramref name="pageUri"/>, or null.</summary>
	IXpsFixedPageReader? GetFixedPage(Uri pageUri);

	/// <summary>The print ticket of the document, or null when it has none.</summary>
	PrintTicket? PrintTicket { get; }

	/// <summary>The part name of the document.</summary>
	Uri Uri { get; }

	/// <summary>The pages of the document.</summary>
	ReadOnlyCollection<IXpsFixedPageReader> FixedPages { get; }

	/// <summary>The document structure of the document, or null.</summary>
	XpsStructure? DocumentStructure { get; }
}

/// <summary>Writes a fixed document of an XPS package.</summary>
public interface IXpsFixedDocumentWriter : IDocumentStructureProvider
{
	/// <summary>Starts the next page.</summary>
	IXpsFixedPageWriter AddFixedPage();

	/// <summary>Stores the document in the package.</summary>
	void Commit();

	/// <summary>Sets the print ticket of the document.</summary>
	PrintTicket PrintTicket { set; }

	/// <summary>The part name of the document.</summary>
	Uri Uri { get; }

	/// <summary>The one-based number of the document in its sequence.</summary>
	int DocumentNumber { get; }
}

/// <summary>Reads the fixed document sequence of an XPS package.</summary>
public interface IXpsFixedDocumentSequenceReader
{
	/// <summary>The document at <paramref name="documentSource"/>, or null.</summary>
	IXpsFixedDocumentReader? GetFixedDocument(Uri documentSource);

	/// <summary>The print ticket of the sequence, or null when it has none.</summary>
	PrintTicket? PrintTicket { get; }

	/// <summary>The part name of the sequence.</summary>
	Uri Uri { get; }

	/// <summary>The documents of the sequence.</summary>
	ReadOnlyCollection<IXpsFixedDocumentReader> FixedDocuments { get; }
}

/// <summary>Writes the fixed document sequence of an XPS package.</summary>
public interface IXpsFixedDocumentSequenceWriter
{
	/// <summary>Starts the next document.</summary>
	IXpsFixedDocumentWriter AddFixedDocument();

	/// <summary>Stores the sequence in the package.</summary>
	void Commit();

	/// <summary>Sets the print ticket of the sequence.</summary>
	PrintTicket PrintTicket { set; }

	/// <summary>The part name of the sequence.</summary>
	Uri Uri { get; }
}
