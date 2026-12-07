#nullable disable
namespace Windows.Data.Xml.Dom;

/// <summary>
/// Options of the XML load members. Document type definitions are not supported: with <c>ProhibitDtd</c> true (the
/// default) a document type declaration is an error, with false it is skipped.
/// </summary>
public sealed class XmlLoadSettings
{
	public bool ElementContentWhiteSpace { get; set; } = true;

	public uint MaxElementDepth { get; set; } = 256;

	public bool ProhibitDtd { get; set; } = true;

	public bool ResolveExternals { get; set; }

	public bool ValidateOnParse { get; set; }
}
