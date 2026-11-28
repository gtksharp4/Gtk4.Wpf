using System.ComponentModel;
using System.Printing;
using System.Windows.Xps.Serialization;

namespace System.Windows.Documents.Serialization;

/// <summary>The level at which a writer reports progress.</summary>
public enum WritingProgressChangeLevel
{
	None = 0,
	FixedDocumentSequenceWritingProgress = 1,
	FixedDocumentWritingProgress = 2,
	FixedPageWritingProgress = 3,
}

/// <summary>Data for <see cref="WritingPrintTicketRequiredEventHandler"/>.</summary>
public class WritingPrintTicketRequiredEventArgs : EventArgs
{
	/// <summary>Creates the data.</summary>
	public WritingPrintTicketRequiredEventArgs(PrintTicketLevel printTicketLevel, int sequence)
	{
		CurrentPrintTicketLevel = printTicketLevel;
		Sequence = sequence;
	}

	/// <summary>The level the ticket is for.</summary>
	public PrintTicketLevel CurrentPrintTicketLevel { get; }

	/// <summary>The number of the document or page.</summary>
	public int Sequence { get; }

	/// <summary>The ticket the handler supplies.</summary>
	public PrintTicket? CurrentPrintTicket { get; set; }
}

/// <summary>Data for <see cref="WritingCompletedEventHandler"/>.</summary>
public class WritingCompletedEventArgs : AsyncCompletedEventArgs
{
	/// <summary>Creates the data.</summary>
	public WritingCompletedEventArgs(bool cancelled, object? state, Exception? exception)
		: base(exception, cancelled, state)
	{
	}
}

/// <summary>Data for <see cref="WritingProgressChangedEventHandler"/>.</summary>
public class WritingProgressChangedEventArgs : ProgressChangedEventArgs
{
	/// <summary>Creates the data.</summary>
	public WritingProgressChangedEventArgs(WritingProgressChangeLevel writingLevel, int number,
		int progressPercentage, object? state) : base(progressPercentage, state)
	{
		WritingLevel = writingLevel;
		Number = number;
	}

	/// <summary>The number of the page, document or sequence.</summary>
	public int Number { get; }

	/// <summary>The level of the item.</summary>
	public WritingProgressChangeLevel WritingLevel { get; }
}

/// <summary>Data for <see cref="WritingCancelledEventHandler"/>.</summary>
public class WritingCancelledEventArgs : EventArgs
{
	/// <summary>Creates the data.</summary>
	public WritingCancelledEventArgs(Exception? exception) => Error = exception;

	/// <summary>The error that cancelled the write, or null.</summary>
	public Exception? Error { get; }
}

/// <summary>Handles <c>WritingPrintTicketRequired</c>.</summary>
public delegate void WritingPrintTicketRequiredEventHandler(object sender, WritingPrintTicketRequiredEventArgs e);

/// <summary>Handles <c>WritingProgressChanged</c>.</summary>
public delegate void WritingProgressChangedEventHandler(object sender, WritingProgressChangedEventArgs e);

/// <summary>Handles <c>WritingCompleted</c>.</summary>
public delegate void WritingCompletedEventHandler(object sender, WritingCompletedEventArgs e);

/// <summary>Handles <c>WritingCancelled</c>.</summary>
public delegate void WritingCancelledEventHandler(object sender, WritingCancelledEventArgs e);
