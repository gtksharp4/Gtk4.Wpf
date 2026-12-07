using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using SysXml = System.Xml;

namespace Windows.Data.Xml.Dom;

/// <summary>The shared behaviour of the DOM wrappers over System.Xml; one wrapper object per System.Xml node.</summary>
static class XmlDom
{
	static readonly ConditionalWeakTable<SysXml.XmlNode, object> _wrappers =
		new ConditionalWeakTable<SysXml.XmlNode, object>();

	static readonly Regex _namespaceDeclaration = new Regex(
		@"xmlns(?::(?<prefix>[^\s=]+))?\s*=\s*(?:""(?<uri>[^""]*)""|'(?<uri>[^']*)')", RegexOptions.Compiled);

	public static SysXml.XmlDocument NewDocument(XmlDocument owner)
	{
		var document = new SysXml.XmlDocument { PreserveWhitespace = true, XmlResolver = null };
		_wrappers.Add(document, owner);
		return document;
	}

	public static IXmlNode? Wrap(SysXml.XmlNode? node)
	{
		if (node == null)
			return null;
		if (_wrappers.TryGetValue(node, out var existing))
			return (IXmlNode)existing;
		IXmlNode wrapper;
		switch (node.NodeType)
		{
			case SysXml.XmlNodeType.Element:
				wrapper = new XmlElement(node);
				break;
			case SysXml.XmlNodeType.Attribute:
				wrapper = new XmlAttribute(node);
				break;
			case SysXml.XmlNodeType.Text:
			case SysXml.XmlNodeType.Whitespace:
			case SysXml.XmlNodeType.SignificantWhitespace:
				wrapper = new XmlText(node);
				break;
			case SysXml.XmlNodeType.CDATA:
				wrapper = new XmlCDataSection(node);
				break;
			case SysXml.XmlNodeType.Comment:
				wrapper = new XmlComment(node);
				break;
			case SysXml.XmlNodeType.ProcessingInstruction:
			case SysXml.XmlNodeType.XmlDeclaration:
				wrapper = new XmlProcessingInstruction(node);
				break;
			case SysXml.XmlNodeType.Document:
				wrapper = new XmlDocument(node);
				break;
			case SysXml.XmlNodeType.DocumentFragment:
				wrapper = new XmlDocumentFragment(node);
				break;
			case SysXml.XmlNodeType.DocumentType:
				wrapper = new XmlDocumentType(node);
				break;
			case SysXml.XmlNodeType.Entity:
				wrapper = new DtdEntity(node);
				break;
			case SysXml.XmlNodeType.Notation:
				wrapper = new DtdNotation(node);
				break;
			case SysXml.XmlNodeType.EntityReference:
				wrapper = new XmlEntityReference(node);
				break;
			default:
				throw new NotSupportedException(
					"The node kind " + node.NodeType + " is not supported.");
		}
		return (IXmlNode)_wrappers.GetValue(node, _ => wrapper);
	}

	public static SysXml.XmlNode? Unwrap(IXmlNode? node)
	{
		switch (node)
		{
			case null:
				return null;
			case XmlElement e:
				return e.Node;
			case XmlAttribute a:
				return a.Node;
			case XmlText t:
				return t.Node;
			case XmlCDataSection c:
				return c.Node;
			case XmlComment m:
				return m.Node;
			case XmlProcessingInstruction p:
				return p.Node;
			case XmlDocument d:
				return d.Node;
			case XmlDocumentFragment f:
				return f.Node;
			case XmlDocumentType t:
				return t.Node;
			case DtdEntity en:
				return en.Node;
			case DtdNotation no:
				return no.Node;
			case XmlEntityReference r:
				return r.Node;
			default:
				throw new ArgumentException("The node is not one of this layer's DOM nodes.", nameof(node));
		}
	}

	public static NodeType TypeOf(SysXml.XmlNode node) =>
		node.NodeType == SysXml.XmlNodeType.XmlDeclaration
			? NodeType.ProcessingInstructionNode
			: node.NodeType == SysXml.XmlNodeType.Whitespace || node.NodeType == SysXml.XmlNodeType.SignificantWhitespace
				? NodeType.TextNode
				: (NodeType)(int)node.NodeType;

	public static XmlNamedNodeMap? AttributesOf(SysXml.XmlNode node) =>
		node.Attributes == null ? null : new XmlNamedNodeMap(node.Attributes);

	public static object? LocalNameOf(SysXml.XmlNode node) =>
		node is SysXml.XmlElement || node is SysXml.XmlAttribute ? node.LocalName : null;

	public static object? NamespaceOf(SysXml.XmlNode node) =>
		(node is SysXml.XmlElement || node is SysXml.XmlAttribute) && node.NamespaceURI.Length > 0
			? node.NamespaceURI
			: null;

	public static string NamespaceArgument(object? namespaceUri) => namespaceUri as string ?? "";

	public static void SetInnerText(SysXml.XmlNode node, string value) => node.InnerText = value;

	public static void SetValue(SysXml.XmlNode node, object? value) => node.Value = value?.ToString();

	public static void SetPrefix(SysXml.XmlNode node, object? value) => node.Prefix = value as string ?? "";

	public static string InstructionData(SysXml.XmlNode node) =>
		node is SysXml.XmlDeclaration declaration ? declaration.Value! : ((SysXml.XmlProcessingInstruction)node).Data;

	public static void SetInstructionData(SysXml.XmlNode node, string value)
	{
		if (node is SysXml.XmlDeclaration declaration)
			declaration.Value = value;
		else
			((SysXml.XmlProcessingInstruction)node).Data = value;
	}

	public static IXmlText SplitCData(SysXml.XmlCDataSection node, int offset)
	{
		var data = node.Data;
		if (offset < 0 || offset > data.Length)
			throw new ArgumentOutOfRangeException(nameof(offset));
		var rest = node.OwnerDocument.CreateCDataSection(data.Substring(offset));
		node.Data = data.Substring(0, offset);
		node.ParentNode?.InsertAfter(rest, node);
		return (IXmlText)Wrap(rest)!;
	}

	public static IXmlNode InsertBefore(SysXml.XmlNode node, IXmlNode newChild, IXmlNode referenceChild) =>
		Wrap(node.InsertBefore(Required(newChild), Unwrap(referenceChild)))!;

	public static IXmlNode ReplaceChild(SysXml.XmlNode node, IXmlNode newChild, IXmlNode referenceChild) =>
		Wrap(node.ReplaceChild(Required(newChild), Required(referenceChild)))!;

	public static IXmlNode RemoveChild(SysXml.XmlNode node, IXmlNode childNode) =>
		Wrap(node.RemoveChild(Required(childNode)))!;

	public static IXmlNode AppendChild(SysXml.XmlNode node, IXmlNode newChild) =>
		Wrap(node.AppendChild(Required(newChild)))!;

	static SysXml.XmlNode Required(IXmlNode node) =>
		Unwrap(node) ?? throw new ArgumentNullException(nameof(node));

	public static IXmlNode SelectSingle(SysXml.XmlNode node, string xpath, object? namespaces)
	{
		if (xpath == null) throw new ArgumentNullException(nameof(xpath));
		var manager = Manager(node, namespaces);
		return Wrap(manager == null ? node.SelectSingleNode(xpath) : node.SelectSingleNode(xpath, manager))!;
	}

	public static XmlNodeList Select(SysXml.XmlNode node, string xpath, object? namespaces)
	{
		if (xpath == null) throw new ArgumentNullException(nameof(xpath));
		var manager = Manager(node, namespaces);
		return new XmlNodeList(manager == null ? node.SelectNodes(xpath)! : node.SelectNodes(xpath, manager)!);
	}

	/// <summary>The namespace declarations of an NS method argument, a string like <c>xmlns:a="uri" xmlns:b="uri"</c>.</summary>
	static SysXml.XmlNamespaceManager? Manager(SysXml.XmlNode node, object? namespaces)
	{
		if (!(namespaces is string declarations) || declarations.Length == 0)
			return null;
		var manager = new SysXml.XmlNamespaceManager(node.OwnerDocument?.NameTable ?? new SysXml.NameTable());
		foreach (Match match in _namespaceDeclaration.Matches(declarations))
			manager.AddNamespace(match.Groups["prefix"].Success ? match.Groups["prefix"].Value : "", match.Groups["uri"].Value);
		return manager;
	}

	public static void Load(SysXml.XmlDocument document, string? uri, TextReader? text, XmlLoadSettings? settings)
	{
		using (var reader = uri != null
			? SysXml.XmlReader.Create(uri, ReaderSettings(settings))
			: SysXml.XmlReader.Create(text!, ReaderSettings(settings)))
			Fill(document, reader);
	}

	public static void LoadBytes(SysXml.XmlDocument document, byte[] bytes, XmlLoadSettings? settings)
	{
		using (var reader = SysXml.XmlReader.Create(new MemoryStream(bytes), ReaderSettings(settings)))
			Fill(document, reader);
	}

	static void Fill(SysXml.XmlDocument document, SysXml.XmlReader reader)
	{
		var loaded = new SysXml.XmlDocument { PreserveWhitespace = true, XmlResolver = null };
		loaded.Load(reader);
		document.RemoveAll();
		foreach (SysXml.XmlNode child in loaded.ChildNodes)
			document.AppendChild(child is SysXml.XmlDocumentType type
				? document.CreateDocumentType(type.Name, type.PublicId, type.SystemId, type.InternalSubset)
				: document.ImportNode(child, true));
	}

	static SysXml.XmlReaderSettings ReaderSettings(XmlLoadSettings? settings)
	{
		settings ??= new XmlLoadSettings();
		return new SysXml.XmlReaderSettings
		{
			DtdProcessing = settings.ProhibitDtd ? SysXml.DtdProcessing.Prohibit : SysXml.DtdProcessing.Parse,
			XmlResolver = null,
			IgnoreWhitespace = !settings.ElementContentWhiteSpace,
			MaxCharactersFromEntities = 10_000_000,
		};
	}
}
