using System.IO;
using System.Printing;
using System.Windows.Media;

namespace System.Windows.Documents.Serialization;

/// <summary>Creates <see cref="SerializerWriter"/> objects for a plug-in document serializer.</summary>
public interface ISerializerFactory
{
	/// <summary>Creates a writer that serialises to <paramref name="stream"/>.</summary>
	SerializerWriter CreateSerializerWriter(Stream stream);

	/// <summary>The name shown to users.</summary>
	string DisplayName { get; }

	/// <summary>The name of the maker of the serializer.</summary>
	string ManufacturerName { get; }

	/// <summary>The web site of the maker of the serializer.</summary>
	Uri ManufacturerWebsite { get; }

	/// <summary>The extension, with its dot, of the files the serializer writes.</summary>
	string DefaultFileExtension { get; }
}

/// <summary>Writes a batch of visuals as the pages of one document.</summary>
public abstract class SerializerWriterCollator
{
	/// <summary>Starts a batch.</summary>
	public abstract void BeginBatchWrite();

	/// <summary>Ends the batch and completes the document.</summary>
	public abstract void EndBatchWrite();

	/// <summary>Writes <paramref name="visual"/> as the next page.</summary>
	public abstract void Write(Visual visual);

	/// <summary>Writes <paramref name="visual"/> as the next page with <paramref name="printTicket"/>.</summary>
	public abstract void Write(Visual visual, PrintTicket printTicket);

	/// <summary>Writes <paramref name="visual"/> asynchronously.</summary>
	public abstract void WriteAsync(Visual visual);

	/// <summary>Writes <paramref name="visual"/> asynchronously.</summary>
	public abstract void WriteAsync(Visual visual, object userState);

	/// <summary>Writes <paramref name="visual"/> asynchronously.</summary>
	public abstract void WriteAsync(Visual visual, PrintTicket printTicket);

	/// <summary>Writes <paramref name="visual"/> asynchronously.</summary>
	public abstract void WriteAsync(Visual visual, PrintTicket printTicket, object userState);

	/// <summary>Cancels an asynchronous write.</summary>
	public abstract void CancelAsync();

	/// <summary>Cancels the batch.</summary>
	public abstract void Cancel();
}

/// <summary>The base of plug-in document serializers: writes visuals, paginated content and fixed documents.</summary>
public abstract class SerializerWriter
{
	/// <summary>Writes <paramref name="visual"/>.</summary>
	public abstract void Write(Visual visual);

	/// <summary>Writes <paramref name="visual"/> with <paramref name="printTicket"/>.</summary>
	public abstract void Write(Visual visual, PrintTicket printTicket);

	/// <summary>Writes <paramref name="visual"/> asynchronously.</summary>
	public abstract void WriteAsync(Visual visual);

	/// <summary>Writes <paramref name="visual"/> asynchronously.</summary>
	public abstract void WriteAsync(Visual visual, object userState);

	/// <summary>Writes <paramref name="visual"/> asynchronously.</summary>
	public abstract void WriteAsync(Visual visual, PrintTicket printTicket);

	/// <summary>Writes <paramref name="visual"/> asynchronously.</summary>
	public abstract void WriteAsync(Visual visual, PrintTicket printTicket, object userState);

	/// <summary>Writes the pages of <paramref name="documentPaginator"/>.</summary>
	public abstract void Write(DocumentPaginator documentPaginator);

	/// <summary>Writes the pages of <paramref name="documentPaginator"/> with <paramref name="printTicket"/>.</summary>
	public abstract void Write(DocumentPaginator documentPaginator, PrintTicket printTicket);

	/// <summary>Writes <paramref name="documentPaginator"/> asynchronously.</summary>
	public abstract void WriteAsync(DocumentPaginator documentPaginator);

	/// <summary>Writes <paramref name="documentPaginator"/> asynchronously.</summary>
	public abstract void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket);

	/// <summary>Writes <paramref name="documentPaginator"/> asynchronously.</summary>
	public abstract void WriteAsync(DocumentPaginator documentPaginator, object userState);

	/// <summary>Writes <paramref name="documentPaginator"/> asynchronously.</summary>
	public abstract void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket, object userState);

	/// <summary>Writes <paramref name="fixedPage"/>.</summary>
	public abstract void Write(FixedPage fixedPage);

	/// <summary>Writes <paramref name="fixedPage"/> with <paramref name="printTicket"/>.</summary>
	public abstract void Write(FixedPage fixedPage, PrintTicket printTicket);

	/// <summary>Writes <paramref name="fixedPage"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedPage fixedPage);

	/// <summary>Writes <paramref name="fixedPage"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedPage fixedPage, PrintTicket printTicket);

	/// <summary>Writes <paramref name="fixedPage"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedPage fixedPage, object userState);

	/// <summary>Writes <paramref name="fixedPage"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedPage fixedPage, PrintTicket printTicket, object userState);

	/// <summary>Writes <paramref name="fixedDocument"/>.</summary>
	public abstract void Write(FixedDocument fixedDocument);

	/// <summary>Writes <paramref name="fixedDocument"/> with <paramref name="printTicket"/>.</summary>
	public abstract void Write(FixedDocument fixedDocument, PrintTicket printTicket);

	/// <summary>Writes <paramref name="fixedDocument"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedDocument fixedDocument);

	/// <summary>Writes <paramref name="fixedDocument"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket);

	/// <summary>Writes <paramref name="fixedDocument"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedDocument fixedDocument, object userState);

	/// <summary>Writes <paramref name="fixedDocument"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket, object userState);

	/// <summary>Writes <paramref name="fixedDocumentSequence"/>.</summary>
	public abstract void Write(FixedDocumentSequence fixedDocumentSequence);

	/// <summary>Writes <paramref name="fixedDocumentSequence"/> with <paramref name="printTicket"/>.</summary>
	public abstract void Write(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket);

	/// <summary>Writes <paramref name="fixedDocumentSequence"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence);

	/// <summary>Writes <paramref name="fixedDocumentSequence"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket);

	/// <summary>Writes <paramref name="fixedDocumentSequence"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence, object userState);

	/// <summary>Writes <paramref name="fixedDocumentSequence"/> asynchronously.</summary>
	public abstract void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket,
		object userState);

	/// <summary>Cancels an asynchronous write.</summary>
	public abstract void CancelAsync();

	/// <summary>Creates a collator that writes visuals as the pages of one document.</summary>
	public abstract SerializerWriterCollator CreateVisualsCollator();

	/// <summary>Creates a collator with tickets for the document sequence and the document.</summary>
	public abstract SerializerWriterCollator CreateVisualsCollator(PrintTicket documentSequencePT,
		PrintTicket documentPT);

	/// <summary>Occurs when the writer needs a print ticket.</summary>
	public abstract event WritingPrintTicketRequiredEventHandler WritingPrintTicketRequired;

	/// <summary>Occurs when writing progresses.</summary>
	public abstract event WritingProgressChangedEventHandler WritingProgressChanged;

	/// <summary>Occurs when writing completes.</summary>
	public abstract event WritingCompletedEventHandler WritingCompleted;

	/// <summary>Occurs when writing is cancelled.</summary>
	public abstract event WritingCancelledEventHandler WritingCancelled;
}
