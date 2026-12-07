#nullable disable
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SysXml = System.Xml;

namespace Windows.Data.Xml.Dom;

/// <summary>The attributes of an element, by name or position.</summary>
public sealed class XmlNamedNodeMap : IReadOnlyList<IXmlNode>
{
	readonly SysXml.XmlNamedNodeMap _map;

	internal XmlNamedNodeMap(SysXml.XmlNamedNodeMap map)
	{
		_map = map;
	}

	public int Count => _map.Count;

	public uint Length => (uint)_map.Count;

	[IndexerName("ReadOnlyListItem")]
	public IXmlNode this[int index] => XmlDom.Wrap(_map.Item(index))!;

	public IXmlNode Item(uint index) => XmlDom.Wrap(index < _map.Count ? _map.Item((int)index) : null)!;

	public IXmlNode GetNamedItem(string name) => XmlDom.Wrap(_map.GetNamedItem(name))!;

	public IXmlNode SetNamedItem(IXmlNode node) => XmlDom.Wrap(_map.SetNamedItem(XmlDom.Unwrap(node)!))!;

	public IXmlNode RemoveNamedItem(string name) => XmlDom.Wrap(_map.RemoveNamedItem(name))!;

	public IXmlNode GetNamedItemNS(object namespaceUri, string name) =>
		XmlDom.Wrap(_map.GetNamedItem(name, XmlDom.NamespaceArgument(namespaceUri)))!;

	public IXmlNode RemoveNamedItemNS(object namespaceUri, string name) =>
		XmlDom.Wrap(_map.RemoveNamedItem(name, XmlDom.NamespaceArgument(namespaceUri)))!;

	public IXmlNode SetNamedItemNS(IXmlNode node) => XmlDom.Wrap(_map.SetNamedItem(XmlDom.Unwrap(node)!))!;

	public IEnumerator<IXmlNode> GetEnumerator()
	{
		for (int i = 0; i < _map.Count; i++)
			yield return XmlDom.Wrap(_map.Item(i))!;
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
