namespace Windows.Data.Xml.Dom;

public enum NodeType
{
	Invalid = 0,
	ElementNode = 1,
	AttributeNode = 2,
	TextNode = 3,
	DataSectionNode = 4,
	EntityReferenceNode = 5,
	EntityNode = 6,
	ProcessingInstructionNode = 7,
	CommentNode = 8,
	DocumentNode = 9,
	DocumentTypeNode = 10,
	DocumentFragmentNode = 11,
	NotationNode = 12,
}

public interface IXmlNodeSelector
{
	IXmlNode SelectSingleNode(string xpath);

	XmlNodeList SelectNodes(string xpath);

	IXmlNode SelectSingleNodeNS(string xpath, object namespaces);

	XmlNodeList SelectNodesNS(string xpath, object namespaces);
}

public interface IXmlNodeSerializer
{
	string InnerText { get; set; }

	string GetXml();
}

public interface IXmlNode : IXmlNodeSelector, IXmlNodeSerializer
{
	XmlNamedNodeMap Attributes { get; }

	XmlNodeList ChildNodes { get; }

	IXmlNode FirstChild { get; }

	IXmlNode LastChild { get; }

	object LocalName { get; }

	object NamespaceUri { get; }

	IXmlNode NextSibling { get; }

	string NodeName { get; }

	NodeType NodeType { get; }

	object NodeValue { get; set; }

	XmlDocument OwnerDocument { get; }

	IXmlNode ParentNode { get; }

	object Prefix { get; set; }

	IXmlNode PreviousSibling { get; }

	bool HasChildNodes();

	IXmlNode InsertBefore(IXmlNode newChild, IXmlNode referenceChild);

	IXmlNode ReplaceChild(IXmlNode newChild, IXmlNode referenceChild);

	IXmlNode RemoveChild(IXmlNode childNode);

	IXmlNode AppendChild(IXmlNode newChild);

	IXmlNode CloneNode(bool deep);

	void Normalize();
}

public interface IXmlCharacterData : IXmlNode
{
	string Data { get; set; }

	uint Length { get; }

	string SubstringData(uint offset, uint count);

	void AppendData(string data);

	void InsertData(uint offset, string data);

	void DeleteData(uint offset, uint count);

	void ReplaceData(uint offset, uint count, string data);
}

public interface IXmlText : IXmlCharacterData
{
	IXmlText SplitText(uint offset);
}
