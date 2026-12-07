#nullable disable
using SysXml = System.Xml;

namespace Windows.Data.Xml.Dom;

public sealed class XmlProcessingInstruction : IXmlNode
{
	internal XmlProcessingInstruction(SysXml.XmlNode node)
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

	public string Data
	{
		get => XmlDom.InstructionData(Node);
		set => XmlDom.SetInstructionData(Node, value);
	}

	public string Target => Node is SysXml.XmlDeclaration ? "xml" : ((SysXml.XmlProcessingInstruction)Node).Target;
}
