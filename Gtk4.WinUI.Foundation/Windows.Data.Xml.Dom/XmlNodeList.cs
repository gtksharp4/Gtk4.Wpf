#nullable disable
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SysXml = System.Xml;

namespace Windows.Data.Xml.Dom;

/// <summary>An ordered list of nodes; a list taken from a node reflects later changes to the document.</summary>
public sealed class XmlNodeList : IReadOnlyList<IXmlNode>
{
	readonly SysXml.XmlNodeList _list;

	internal XmlNodeList(SysXml.XmlNodeList list)
	{
		_list = list;
	}

	public int Count => _list.Count;

	public uint Length => (uint)_list.Count;

	[IndexerName("ReadOnlyListItem")]
	public IXmlNode this[int index] => XmlDom.Wrap(_list[index])!;

	public IXmlNode Item(uint index) => XmlDom.Wrap(index < _list.Count ? _list[(int)index] : null)!;

	public IEnumerator<IXmlNode> GetEnumerator()
	{
		for (int i = 0; i < _list.Count; i++)
			yield return XmlDom.Wrap(_list[i])!;
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
