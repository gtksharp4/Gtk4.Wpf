namespace System.Windows.Xps.Serialization;

/// <summary>The level of a print ticket in an XPS package.</summary>
public enum PrintTicketLevel
{
	None = 0,
	FixedDocumentSequencePrintTicket = 1,
	FixedDocumentPrintTicket = 2,
	FixedPagePrintTicket = 3,
}
