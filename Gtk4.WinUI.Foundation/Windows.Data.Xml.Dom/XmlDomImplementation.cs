#nullable disable
using SysXml = System.Xml;

namespace Windows.Data.Xml.Dom;

public sealed class XmlDomImplementation
{
	internal XmlDomImplementation()
	{
	}

	public bool HasFeature(string feature, object version) =>
		new SysXml.XmlImplementation().HasFeature(feature, version as string);
}
