#nullable disable
namespace Windows.Data.Xml.Dom;

/// <summary>
/// Options of the XML load members. With <c>ProhibitDtd</c> true (the default) a document type declaration is an error;
/// with false the internal subset is parsed into <see cref="XmlDocument.Doctype"/> (entities and notations, read-only
/// in effect: they are not resolved against external files, and an external subset is not loaded).
/// </summary>
public sealed class XmlLoadSettings
{
	public bool ElementContentWhiteSpace { get; set; } = true;

	public uint MaxElementDepth { get; set; } = 256;

	public bool ProhibitDtd { get; set; } = true;

	public bool ResolveExternals { get; set; }

	public bool ValidateOnParse { get; set; }
}
