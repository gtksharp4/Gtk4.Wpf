#nullable disable
using SysXml = System.Xml;

namespace Windows.Data.Xml.Dom;

public sealed class XmlText : IXmlText
{
	internal XmlText(SysXml.XmlNode node)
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

	public string NodeName => "#text";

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
		get => ((SysXml.XmlCharacterData)Node).Data;
		set => ((SysXml.XmlCharacterData)Node).Data = value;
	}

	public uint Length => (uint)((SysXml.XmlCharacterData)Node).Length;

	public string SubstringData(uint offset, uint count) =>
		((SysXml.XmlCharacterData)Node).Substring((int)offset, (int)count);

	public void AppendData(string data) => ((SysXml.XmlCharacterData)Node).AppendData(data);

	public void InsertData(uint offset, string data) => ((SysXml.XmlCharacterData)Node).InsertData((int)offset, data);

	public void DeleteData(uint offset, uint count) => ((SysXml.XmlCharacterData)Node).DeleteData((int)offset, (int)count);

	public void ReplaceData(uint offset, uint count, string data) =>
		((SysXml.XmlCharacterData)Node).ReplaceData((int)offset, (int)count, data);

	public IXmlText SplitText(uint offset)
	{
		var chars = (SysXml.XmlCharacterData)Node;
		var data = chars.Data;
		if (offset > data.Length)
			throw new global::System.ArgumentOutOfRangeException(nameof(offset));
		var rest = Node.OwnerDocument.CreateTextNode(data.Substring((int)offset));
		chars.Data = data.Substring(0, (int)offset);
		Node.ParentNode?.InsertAfter(rest, Node);
		return (IXmlText)XmlDom.Wrap(rest)!;
	}
}
