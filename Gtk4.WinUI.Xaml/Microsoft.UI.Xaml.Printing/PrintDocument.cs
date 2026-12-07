using System;
using System.Collections.Generic;
using global::Windows.Graphics.Printing;

namespace Microsoft.UI.Xaml.Printing;

public enum PreviewPageCountType
{
	Final = 0,
	Intermediate = 1,
}

public sealed class AddPagesEventArgs
{
	public AddPagesEventArgs()
	{
		PrintTaskOptions = null!;
	}

	internal AddPagesEventArgs(PrintTaskOptions options)
	{
		PrintTaskOptions = options;
	}

	public PrintTaskOptions PrintTaskOptions { get; }
}

public sealed class GetPreviewPageEventArgs
{
	public GetPreviewPageEventArgs()
	{
	}

	internal GetPreviewPageEventArgs(int pageNumber)
	{
		PageNumber = pageNumber;
	}

	public int PageNumber { get; }
}

public sealed class PaginateEventArgs
{
	public PaginateEventArgs()
	{
		PrintTaskOptions = null!;
	}

	internal PaginateEventArgs(PrintTaskOptions options, int currentPreviewPageNumber)
	{
		PrintTaskOptions = options;
		CurrentPreviewPageNumber = currentPreviewPageNumber;
	}

	public int CurrentPreviewPageNumber { get; }

	public PrintTaskOptions PrintTaskOptions { get; }
}

public delegate void AddPagesEventHandler(object sender, AddPagesEventArgs e);

public delegate void GetPreviewPageEventHandler(object sender, GetPreviewPageEventArgs e);

public delegate void PaginateEventHandler(object sender, PaginateEventArgs e);

/// <summary>
/// The pages of a print job, built by the app in the <c>Paginate</c> and <c>AddPages</c> handlers. The print job
/// (<see cref="PrintManager"/>) raises <c>Paginate</c>, then <c>AddPages</c>, and prints the elements given to
/// <see cref="AddPage"/> in order. There is no print preview on GTK: <c>GetPreviewPage</c> is never raised and
/// <see cref="InvalidatePreview"/> does nothing; <see cref="SetPreviewPageCount"/> and <see cref="SetPreviewPage"/> only
/// record what they are given.
/// </summary>
public class PrintDocument : DependencyObject
{
	readonly List<UIElement> _pages = new List<UIElement>();
	readonly Dictionary<int, UIElement> _previews = new Dictionary<int, UIElement>();

	public PrintDocument()
	{
		SetValue(DocumentSourceProperty, new PrintDocumentSource(this));
	}

	public static DependencyProperty DocumentSourceProperty { get; } = DependencyProperty.Register(
		nameof(DocumentSource), typeof(IPrintDocumentSource), typeof(PrintDocument), new PropertyMetadata(null!));

	public IPrintDocumentSource DocumentSource => (IPrintDocumentSource)GetValue(DocumentSourceProperty);

	public event AddPagesEventHandler? AddPages;

#pragma warning disable CS0067 // no preview on GTK: the event exists for source compatibility and is never raised
	public event GetPreviewPageEventHandler? GetPreviewPage;
#pragma warning restore CS0067

	public event PaginateEventHandler? Paginate;

	/// <summary>The page count the last <see cref="SetPreviewPageCount"/> gave; zero before any.</summary>
	internal int PreviewPageCount { get; private set; }

	/// <summary>True after <see cref="AddPagesComplete"/> in the current run of <c>AddPages</c>.</summary>
	internal bool AddPagesCompleted { get; private set; }

	/// <summary>The elements added by the last run, in order.</summary>
	internal IReadOnlyList<UIElement> Pages => _pages;

	public void AddPage(UIElement pageVisual)
	{
		if (pageVisual == null)
			throw new ArgumentNullException(nameof(pageVisual));
		_pages.Add(pageVisual);
	}

	public void AddPagesComplete() => AddPagesCompleted = true;

	public void SetPreviewPageCount(int count, PreviewPageCountType type)
	{
		if (count < 0)
			throw new ArgumentOutOfRangeException(nameof(count));
		PreviewPageCount = count;
	}

	public void SetPreviewPage(int pageNumber, UIElement pageVisual)
	{
		if (pageNumber < 1)
			throw new ArgumentOutOfRangeException(nameof(pageNumber));
		_previews[pageNumber] = pageVisual ?? throw new ArgumentNullException(nameof(pageVisual));
	}

	public void InvalidatePreview()
	{
	}

	/// <summary>How long a job waits for <see cref="AddPagesComplete"/> after the <c>AddPages</c> handlers returned.</summary>
	internal static TimeSpan AddPagesTimeout { get; set; } = TimeSpan.FromSeconds(10);

	/// <summary>Runs <c>Paginate</c> then <c>AddPages</c> for a job with <paramref name="options"/>; returns the pages.</summary>
	internal IReadOnlyList<UIElement> BuildPages(PrintTaskOptions options)
	{
		_pages.Clear();
		AddPagesCompleted = false;
		PreviewPageCount = 0;
		_previews.Clear();
		Paginate?.Invoke(this, new PaginateEventArgs(options, 1));
		AddPages?.Invoke(this, new AddPagesEventArgs(options));
		WaitForAddPagesComplete();
		return _pages.ToArray();
	}

	// An app may add pages later and call AddPagesComplete then: keep the GTK loop running until it does.
	void WaitForAddPagesComplete()
	{
		var end = DateTime.UtcNow + AddPagesTimeout;
		while (!AddPagesCompleted && DateTime.UtcNow < end)
		{
			if (Gtk.Application.EventsPending())
				Gtk.Application.RunIteration(false);
			else
				global::System.Threading.Thread.Sleep(5);
		}
	}
}

/// <summary>What <see cref="PrintDocument.DocumentSource"/> hands to a print task.</summary>
sealed class PrintDocumentSource : IPrintDocumentSource
{
	public PrintDocumentSource(PrintDocument document)
	{
		Document = document;
	}

	public PrintDocument Document { get; }
}
