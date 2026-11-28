using System.Collections.Generic;
using System.IO;
using System.Printing;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Documents.Serialization;
using System.Windows.Media;
using System.Windows.Xps.Packaging;

namespace System.Windows.Xps.Serialization;

/// <summary>
/// The built-in XPS serializer: <see cref="SerializerProvider"/> lists it as "XPS Document" (<c>.xps</c>) and its
/// writers store fixed documents, paginated content and visuals as an XPS package in the stream.
/// </summary>
/// <remarks>
/// Fixed content is stored as it is (pages read from an XPS package keep their fonts and images). Paginated content and
/// visuals are stored as one page per page or visual holding a <c>Glyphs</c> element for each text run of the visual
/// tree (<see cref="VisualTreeHelper.GetDrawing"/>) without an embedded font; shapes, images and the transforms of
/// child visuals are not stored. Async writes run synchronously and then raise <c>WritingCompleted</c>; print
/// tickets are accepted but not stored.
/// </remarks>
public class XpsSerializerFactory : ISerializerFactory
{
	/// <summary>Creates the factory.</summary>
	public XpsSerializerFactory()
	{
	}

	/// <inheritdoc/>
	public SerializerWriter CreateSerializerWriter(Stream stream)
	{
		if (stream == null) throw new ArgumentNullException(nameof(stream));
		return new XpsSerializerWriter(stream);
	}

	/// <inheritdoc/>
	public string DisplayName => "XPS Document";

	/// <inheritdoc/>
	public string ManufacturerName => "Gtk4.Wpf";

	/// <inheritdoc/>
	public Uri ManufacturerWebsite => new Uri("https://github.com/");

	/// <inheritdoc/>
	public string DefaultFileExtension => ".xps";
}

sealed class XpsSerializerWriter : SerializerWriter
{
	readonly Stream _stream;

	internal XpsSerializerWriter(Stream stream) => _stream = stream;

	public override event WritingPrintTicketRequiredEventHandler? WritingPrintTicketRequired;

	public override event WritingProgressChangedEventHandler? WritingProgressChanged;

	public override event WritingCompletedEventHandler? WritingCompleted;

	public override event WritingCancelledEventHandler? WritingCancelled;

	void Store(Action<XpsSequenceWriter> fill)
	{
		RaisePrintTicketRequired();
		var builder = new XpsSequenceWriter();
		fill(builder);
		var buffer = new MemoryStream();
		var package = XpsPackage.OpenStream(buffer, FileAccess.ReadWrite);
		try
		{
			builder.Save(package);
		}
		finally
		{
			package.Dispose();
		}
		byte[] bytes = buffer.ToArray();
		_stream.Write(bytes, 0, bytes.Length);
		_stream.Flush();
	}

	bool _written;

	// As in WPF, a serializer writer writes one document.
	void BeginWrite()
	{
		if (_written)
			throw new InvalidOperationException("The writer has already written its document.");
		_written = true;
	}

	void Run(Action<XpsSequenceWriter> fill)
	{
		BeginWrite();
		Store(fill);
	}

	void RunAsync(Action<XpsSequenceWriter> fill, object? userState)
	{
		BeginWrite();
		try
		{
			Store(fill);
		}
		catch (Exception e) when (!(e is OutOfMemoryException))
		{
			// A failed write completes with the error; WritingCancelled is for CancelAsync.
			WritingCompleted?.Invoke(this, new WritingCompletedEventArgs(false, userState, e));
			return;
		}
		WritingCompleted?.Invoke(this, new WritingCompletedEventArgs(false, userState, null));
	}

	// ---- content -> sequence builder

	static void AddFixedPage(XpsSequenceWriter builder, FixedPage page)
	{
		var content = new PageContent();
		((System.Windows.Markup.IAddChild)content).AddChild(page);
		var document = new FixedDocument();
		document.Pages.Add(content);
		builder.AddDocument(document);
	}

	void AddPaginator(XpsSequenceWriter builder, DocumentPaginator paginator)
	{
		switch (paginator.Source)
		{
			case FixedDocumentSequence sequence:
				foreach (var reference in sequence.References)
					builder.AddDocument(reference.GetDocument(false));
				return;
			case FixedDocument fixedDocument:
				builder.AddDocument(fixedDocument);
				return;
		}
		var document = new FixedDocument();
		int count = paginator.PageCount;
		for (int i = 0; i < count; i++)
		{
			using (var page = paginator.GetPage(i))
			{
				if (page.Visual == null)
					continue;
				var content = new PageContent();
				((System.Windows.Markup.IAddChild)content).AddChild(XpsVisualPage.Build(page.Visual, page.Size));
				document.Pages.Add(content);
			}
			WritingProgressChanged?.Invoke(this, new WritingProgressChangedEventArgs(
				WritingProgressChangeLevel.FixedPageWritingProgress, i + 1, (i + 1) * 100 / count, null));
		}
		builder.AddDocument(document);
	}

	// ---- Visual

	public override void Write(Visual visual) => Write(visual, null!);

	public override void Write(Visual visual, PrintTicket printTicket)
	{
		if (visual == null) throw new ArgumentNullException(nameof(visual));
		Run(b => AddFixedPage(b, XpsVisualPage.Build(visual, Size.Empty)));
	}

	public override void WriteAsync(Visual visual) => WriteAsync(visual, null!, null!);

	public override void WriteAsync(Visual visual, object userState) => WriteAsync(visual, null!, userState);

	public override void WriteAsync(Visual visual, PrintTicket printTicket) => WriteAsync(visual, printTicket, null!);

	public override void WriteAsync(Visual visual, PrintTicket printTicket, object userState)
	{
		if (visual == null) throw new ArgumentNullException(nameof(visual));
		RunAsync(b => AddFixedPage(b, XpsVisualPage.Build(visual, Size.Empty)), userState);
	}

	// ---- DocumentPaginator

	public override void Write(DocumentPaginator documentPaginator) => Write(documentPaginator, null!);

	public override void Write(DocumentPaginator documentPaginator, PrintTicket printTicket)
	{
		if (documentPaginator == null) throw new ArgumentNullException(nameof(documentPaginator));
		Run(b => AddPaginator(b, documentPaginator));
	}

	public override void WriteAsync(DocumentPaginator documentPaginator) =>
		WriteAsync(documentPaginator, null!, null!);

	public override void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket) =>
		WriteAsync(documentPaginator, printTicket, null!);

	public override void WriteAsync(DocumentPaginator documentPaginator, object userState) =>
		WriteAsync(documentPaginator, null!, userState);

	public override void WriteAsync(DocumentPaginator documentPaginator, PrintTicket printTicket, object userState)
	{
		if (documentPaginator == null) throw new ArgumentNullException(nameof(documentPaginator));
		RunAsync(b => AddPaginator(b, documentPaginator), userState);
	}

	// ---- FixedPage

	public override void Write(FixedPage fixedPage) => Write(fixedPage, null!);

	public override void Write(FixedPage fixedPage, PrintTicket printTicket)
	{
		if (fixedPage == null) throw new ArgumentNullException(nameof(fixedPage));
		Run(b => AddFixedPage(b, fixedPage));
	}

	public override void WriteAsync(FixedPage fixedPage) => WriteAsync(fixedPage, null!, null!);

	public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket) =>
		WriteAsync(fixedPage, printTicket, null!);

	public override void WriteAsync(FixedPage fixedPage, object userState) => WriteAsync(fixedPage, null!, userState);

	public override void WriteAsync(FixedPage fixedPage, PrintTicket printTicket, object userState)
	{
		if (fixedPage == null) throw new ArgumentNullException(nameof(fixedPage));
		RunAsync(b => AddFixedPage(b, fixedPage), userState);
	}

	// ---- FixedDocument

	public override void Write(FixedDocument fixedDocument) => Write(fixedDocument, null!);

	public override void Write(FixedDocument fixedDocument, PrintTicket printTicket)
	{
		if (fixedDocument == null) throw new ArgumentNullException(nameof(fixedDocument));
		Run(b => b.AddDocument(fixedDocument));
	}

	public override void WriteAsync(FixedDocument fixedDocument) => WriteAsync(fixedDocument, null!, null!);

	public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket) =>
		WriteAsync(fixedDocument, printTicket, null!);

	public override void WriteAsync(FixedDocument fixedDocument, object userState) =>
		WriteAsync(fixedDocument, null!, userState);

	public override void WriteAsync(FixedDocument fixedDocument, PrintTicket printTicket, object userState)
	{
		if (fixedDocument == null) throw new ArgumentNullException(nameof(fixedDocument));
		RunAsync(b => b.AddDocument(fixedDocument), userState);
	}

	// ---- FixedDocumentSequence

	static void AddSequence(XpsSequenceWriter builder, FixedDocumentSequence sequence)
	{
		foreach (var reference in sequence.References)
			builder.AddDocument(reference.GetDocument(false));
	}

	public override void Write(FixedDocumentSequence fixedDocumentSequence) => Write(fixedDocumentSequence, null!);

	public override void Write(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket)
	{
		if (fixedDocumentSequence == null) throw new ArgumentNullException(nameof(fixedDocumentSequence));
		Run(b => AddSequence(b, fixedDocumentSequence));
	}

	public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence) =>
		WriteAsync(fixedDocumentSequence, null!, null!);

	public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket) =>
		WriteAsync(fixedDocumentSequence, printTicket, null!);

	public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, object userState) =>
		WriteAsync(fixedDocumentSequence, null!, userState);

	public override void WriteAsync(FixedDocumentSequence fixedDocumentSequence, PrintTicket printTicket,
		object userState)
	{
		if (fixedDocumentSequence == null) throw new ArgumentNullException(nameof(fixedDocumentSequence));
		RunAsync(b => AddSequence(b, fixedDocumentSequence), userState);
	}

	public override void CancelAsync()
	{
		// Async writes complete before they return, so there is nothing to stop; the cancellation is only reported.
		WritingCancelled?.Invoke(this, new WritingCancelledEventArgs(null));
	}

	public override SerializerWriterCollator CreateVisualsCollator() => new Collator(this);

	public override SerializerWriterCollator CreateVisualsCollator(PrintTicket documentSequencePT,
		PrintTicket documentPT) => new Collator(this);

	void RaisePrintTicketRequired() =>
		WritingPrintTicketRequired?.Invoke(this, new WritingPrintTicketRequiredEventArgs(
			PrintTicketLevel.FixedDocumentSequencePrintTicket, 0));

	/// <summary>Collects visuals and writes them as the pages of one document when the batch ends.</summary>
	sealed class Collator : SerializerWriterCollator
	{
		readonly XpsSerializerWriter _owner;
		List<Visual>? _batch;

		internal Collator(XpsSerializerWriter owner) => _owner = owner;

		public override void BeginBatchWrite()
		{
			if (_batch != null)
				throw new InvalidOperationException("A batch is already open.");
			_batch = new List<Visual>();
		}

		public override void EndBatchWrite()
		{
			var batch = _batch ?? throw new InvalidOperationException("No batch is open.");
			_batch = null;
			_owner.Store(b =>
			{
				var document = new FixedDocument();
				foreach (var visual in batch)
				{
					var content = new PageContent();
					((System.Windows.Markup.IAddChild)content).AddChild(XpsVisualPage.Build(visual, Size.Empty));
					document.Pages.Add(content);
				}
				b.AddDocument(document);
			});
		}

		public override void Write(Visual visual)
		{
			if (visual == null) throw new ArgumentNullException(nameof(visual));
			(_batch ?? throw new InvalidOperationException("No batch is open.")).Add(visual);
		}

		public override void Write(Visual visual, PrintTicket printTicket) => Write(visual);

		public override void WriteAsync(Visual visual) => Write(visual);

		public override void WriteAsync(Visual visual, object userState) => Write(visual);

		public override void WriteAsync(Visual visual, PrintTicket printTicket) => Write(visual);

		public override void WriteAsync(Visual visual, PrintTicket printTicket, object userState) => Write(visual);

		public override void CancelAsync() => Cancel();

		public override void Cancel() => _batch = null;
	}
}

/// <summary>Builds a fixed page of Glyphs from the text runs of a visual tree.</summary>
static class XpsVisualPage
{
	internal static FixedPage Build(Visual root, Size size)
	{
		var canvas = new Canvas();
		double right = 0, bottom = 0;
		Walk(root, root, canvas, ref right, ref bottom);
		var page = new FixedPage
		{
			Width = size.IsEmpty || size.Width <= 0 ? Math.Max(816, Math.Ceiling(right)) : size.Width,
			Height = size.IsEmpty || size.Height <= 0 ? Math.Max(1056, Math.Ceiling(bottom)) : size.Height,
		};
		page.Children.Add(canvas);
		return page;
	}

	static void Walk(Visual root, Visual visual, Canvas canvas, ref double right, ref double bottom)
	{
		var drawing = VisualTreeHelper.GetDrawing(visual);
		if (drawing != null)
		{
			Point offset = Offset(root, visual);
			Collect(drawing, offset, canvas, ref right, ref bottom);
		}
		int count = VisualTreeHelper.GetChildrenCount(visual);
		for (int i = 0; i < count; i++)
			if (VisualTreeHelper.GetChild(visual, i) is Visual child)
				Walk(root, child, canvas, ref right, ref bottom);
	}

	static Point Offset(Visual root, Visual visual)
	{
		if (ReferenceEquals(root, visual))
			return new Point(0, 0);
		try
		{
			return visual.TransformToAncestor(root).Transform(new Point(0, 0));
		}
		catch (InvalidOperationException)
		{
			return new Point(0, 0);
		}
	}

	static void Collect(
		System.Windows.Media.Drawing drawing, Point offset, Canvas canvas, ref double right, ref double bottom)
	{
		if (drawing is DrawingGroup group)
		{
			foreach (var child in group.Children)
				Collect(child, offset, canvas, ref right, ref bottom);
			return;
		}
		if (!(drawing is GlyphRunDrawing { GlyphRun: { } run } glyphs) || run.Text.Length == 0)
			return;
		var box = run.ComputeAlignmentBox();
		right = Math.Max(right, offset.X + box.Right);
		bottom = Math.Max(bottom, offset.Y + box.Bottom);
		canvas.Children.Add(new Glyphs
		{
			UnicodeString = run.Text,
			FontRenderingEmSize = run.FontRenderingEmSize,
			OriginX = offset.X + run.BaselineOrigin.X,
			OriginY = offset.Y + run.BaselineOrigin.Y,
			Fill = glyphs.ForegroundBrush ?? Brushes.Black,
		});
	}
}
