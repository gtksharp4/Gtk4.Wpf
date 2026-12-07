#nullable disable
using SysXml = System.Xml;

namespace Windows.Data.Xml.Dom;

public sealed class XmlElement : IXmlNode
{
	internal XmlElement(SysXml.XmlNode node)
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

	public string TagName => Node.Name;

	public string GetAttribute(string attributeName) => ((SysXml.XmlElement)Node).GetAttribute(attributeName);

	public void SetAttribute(string attributeName, string attributeValue) =>
		((SysXml.XmlElement)Node).SetAttribute(attributeName, attributeValue);

	public void RemoveAttribute(string attributeName) => ((SysXml.XmlElement)Node).RemoveAttribute(attributeName);

	public XmlAttribute GetAttributeNode(string attributeName) =>
		(XmlAttribute)XmlDom.Wrap(((SysXml.XmlElement)Node).GetAttributeNode(attributeName))!;

	public XmlAttribute SetAttributeNode(XmlAttribute newAttribute) =>
		(XmlAttribute)XmlDom.Wrap(((SysXml.XmlElement)Node).SetAttributeNode((SysXml.XmlAttribute)XmlDom.Unwrap(newAttribute)))!;

	public XmlAttribute RemoveAttributeNode(XmlAttribute attributeNode) =>
		(XmlAttribute)XmlDom.Wrap(((SysXml.XmlElement)Node).RemoveAttributeNode((SysXml.XmlAttribute)XmlDom.Unwrap(attributeNode)))!;

	public XmlNodeList GetElementsByTagName(string tagName) => new XmlNodeList(((SysXml.XmlElement)Node).GetElementsByTagName(tagName));

	public void SetAttributeNS(object namespaceUri, string qualifiedName, string value) =>
		((SysXml.XmlElement)Node).SetAttribute(qualifiedName, XmlDom.NamespaceArgument(namespaceUri), value);

	public string GetAttributeNS(object namespaceUri, string localName) =>
		((SysXml.XmlElement)Node).GetAttribute(localName, XmlDom.NamespaceArgument(namespaceUri));

	public void RemoveAttributeNS(object namespaceUri, string localName) =>
		((SysXml.XmlElement)Node).RemoveAttribute(localName, XmlDom.NamespaceArgument(namespaceUri));

	public XmlAttribute SetAttributeNodeNS(XmlAttribute newAttribute) =>
		(XmlAttribute)XmlDom.Wrap(((SysXml.XmlElement)Node).SetAttributeNode((SysXml.XmlAttribute)XmlDom.Unwrap(newAttribute)))!;

	public XmlAttribute GetAttributeNodeNS(object namespaceUri, string localName) =>
		(XmlAttribute)XmlDom.Wrap(((SysXml.XmlElement)Node).GetAttributeNode(localName, XmlDom.NamespaceArgument(namespaceUri)))!;
}
