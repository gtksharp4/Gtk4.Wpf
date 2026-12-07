#nullable disable
using System;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Streams;
using SysXml = System.Xml;

namespace Windows.Data.Xml.Dom;

public sealed class XmlDocument : IXmlNode
{
	public XmlDocument()
	{
		Node = XmlDom.NewDocument(this);
	}

	internal XmlDocument(SysXml.XmlNode node)
	{
		Node = node;
	}

	internal SysXml.XmlNode Node { get; }

	public XmlNamedNodeMap Attributes => XmlDom.AttributesOf(Node);

	public XmlNodeList ChildNodes => new XmlNodeList(Node.ChildNodes);

	public IXmlNode FirstChild => XmlDom.Wrap(Node.FirstChild);

	public string InnerText
	{
		get => Node.InnerText;
		set => XmlDom.SetInnerText(Node, value);
	}

	public IXmlNode LastChild => XmlDom.Wrap(Node.LastChild);

	public object LocalName => XmlDom.LocalNameOf(Node);

	public object NamespaceUri => XmlDom.NamespaceOf(Node);

	public IXmlNode NextSibling => XmlDom.Wrap(Node.NextSibling);

	public string NodeName => Node.Name;

	public NodeType NodeType => XmlDom.TypeOf(Node);

	public object NodeValue
	{
		get => Node.Value;
		set => XmlDom.SetValue(Node, value);
	}

	public XmlDocument OwnerDocument => Node is SysXml.XmlDocument ? null! : (XmlDocument)XmlDom.Wrap(Node.OwnerDocument)!;

	public IXmlNode ParentNode => XmlDom.Wrap(Node is SysXml.XmlAttribute ? null : Node.ParentNode);

	public object Prefix
	{
		get => string.IsNullOrEmpty(Node.Prefix) ? null! : Node.Prefix;
		set => XmlDom.SetPrefix(Node, value);
	}

	public IXmlNode PreviousSibling => XmlDom.Wrap(Node.PreviousSibling);

	public bool HasChildNodes() => Node.HasChildNodes;

	public IXmlNode InsertBefore(IXmlNode newChild, IXmlNode referenceChild) =>
		XmlDom.InsertBefore(Node, newChild, referenceChild);

	public IXmlNode ReplaceChild(IXmlNode newChild, IXmlNode referenceChild) =>
		XmlDom.ReplaceChild(Node, newChild, referenceChild);

	public IXmlNode RemoveChild(IXmlNode childNode) => XmlDom.RemoveChild(Node, childNode);

	public IXmlNode AppendChild(IXmlNode newChild) => XmlDom.AppendChild(Node, newChild);

	public IXmlNode CloneNode(bool deep) => XmlDom.Wrap(Node.CloneNode(deep))!;

	public void Normalize() => Node.Normalize();

	public string GetXml() => Node.OuterXml;

	public IXmlNode SelectSingleNode(string xpath) => XmlDom.SelectSingle(Node, xpath, null);

	public XmlNodeList SelectNodes(string xpath) => XmlDom.Select(Node, xpath, null);

	public IXmlNode SelectSingleNodeNS(string xpath, object namespaces) => XmlDom.SelectSingle(Node, xpath, namespaces);

	public XmlNodeList SelectNodesNS(string xpath, object namespaces) => XmlDom.Select(Node, xpath, namespaces);

	SysXml.XmlDocument Doc => (SysXml.XmlDocument)Node;

	public XmlElement DocumentElement => (XmlElement)XmlDom.Wrap(Doc.DocumentElement)!;

	public string DocumentUri => Doc.BaseURI;

	public static IAsyncOperation<XmlDocument> LoadFromUriAsync(Uri uri) => LoadFromUriAsync(uri, null!);

	public static IAsyncOperation<XmlDocument> LoadFromUriAsync(Uri uri, XmlLoadSettings loadSettings)
	{
		if (uri == null) throw new ArgumentNullException(nameof(uri));
		return Async.Run(() =>
		{
			var document = new XmlDocument();
			XmlDom.Load(document.Doc, uri.AbsoluteUri, null, loadSettings);
			return document;
		});
	}

	public static IAsyncOperation<XmlDocument> LoadFromFileAsync(IStorageFile file) => LoadFromFileAsync(file, null!);

	public static IAsyncOperation<XmlDocument> LoadFromFileAsync(IStorageFile file, XmlLoadSettings loadSettings)
	{
		if (file == null) throw new ArgumentNullException(nameof(file));
		return Async.Run(() =>
		{
			var document = new XmlDocument();
			XmlDom.LoadBytes(document.Doc, File.ReadAllBytes(file.Path), loadSettings);
			return document;
		});
	}

	public XmlElement CreateElement(string tagName) => (XmlElement)XmlDom.Wrap(Doc.CreateElement(tagName))!;

	public XmlDocumentFragment CreateDocumentFragment() => (XmlDocumentFragment)XmlDom.Wrap(Doc.CreateDocumentFragment())!;

	public XmlText CreateTextNode(string data) => (XmlText)XmlDom.Wrap(Doc.CreateTextNode(data))!;

	public XmlComment CreateComment(string data) => (XmlComment)XmlDom.Wrap(Doc.CreateComment(data))!;

	public XmlProcessingInstruction CreateProcessingInstruction(string target, string data) =>
		(XmlProcessingInstruction)XmlDom.Wrap(Doc.CreateProcessingInstruction(target, data))!;

	public XmlAttribute CreateAttribute(string name) => (XmlAttribute)XmlDom.Wrap(Doc.CreateAttribute(name))!;

	public XmlCDataSection CreateCDataSection(string data) => (XmlCDataSection)XmlDom.Wrap(Doc.CreateCDataSection(data))!;

	public XmlEntityReference CreateEntityReference(string name) =>
		(XmlEntityReference)XmlDom.Wrap(Doc.CreateEntityReference(name))!;

	/// <summary>The document type declaration, or null when the document has none.</summary>
	public XmlDocumentType Doctype => (XmlDocumentType)XmlDom.Wrap(Doc.DocumentType);

	public XmlDomImplementation Implementation => new XmlDomImplementation();

	public XmlAttribute CreateAttributeNS(object namespaceUri, string qualifiedName) =>
		(XmlAttribute)XmlDom.Wrap(Doc.CreateAttribute(qualifiedName, XmlDom.NamespaceArgument(namespaceUri)))!;

	public XmlElement CreateElementNS(object namespaceUri, string qualifiedName) =>
		(XmlElement)XmlDom.Wrap(Doc.CreateElement(qualifiedName, XmlDom.NamespaceArgument(namespaceUri)))!;

	public XmlNodeList GetElementsByTagName(string tagName) => new XmlNodeList(Doc.GetElementsByTagName(tagName));

	public XmlElement GetElementById(string elementId) => (XmlElement)XmlDom.Wrap(Doc.GetElementById(elementId))!;

	public IXmlNode ImportNode(IXmlNode node, bool deep) => XmlDom.Wrap(Doc.ImportNode(XmlDom.Unwrap(node), deep))!;

	public void LoadXml(string xml) => LoadXml(xml, null!);

	public void LoadXml(string xml, XmlLoadSettings loadSettings)
	{
		if (xml == null) throw new ArgumentNullException(nameof(xml));
		XmlDom.Load(Doc, null, new StringReader(xml), loadSettings);
	}

	public void LoadXmlFromBuffer(IBuffer buffer) => LoadXmlFromBuffer(buffer, null!);

	public void LoadXmlFromBuffer(IBuffer buffer, XmlLoadSettings loadSettings)
	{
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		XmlDom.LoadBytes(Doc, buffer.ToArray(), loadSettings);
	}

	public IAsyncAction SaveToFileAsync(IStorageFile file)
	{
		if (file == null) throw new ArgumentNullException(nameof(file));
		var xml = Doc.OuterXml;
		return Async.Run(() => File.WriteAllText(file.Path, xml, new UTF8Encoding(false)));
	}
}
