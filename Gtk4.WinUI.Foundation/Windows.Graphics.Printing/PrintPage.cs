using System;
using Windows.Foundation;

namespace Windows.Graphics.Printing;

/// <summary>The size of a page and the area of it a printer can paint, in device-independent pixels (1/96 inch).</summary>
public struct PrintPageDescription
{
	public Size PageSize;

	public Rect ImageableRect;

	public uint DpiX;

	public uint DpiY;

	public PrintPageDescription(Size _PageSize, Rect _ImageableRect, uint _DpiX, uint _DpiY)
	{
		PageSize = _PageSize;
		ImageableRect = _ImageableRect;
		DpiX = _DpiX;
		DpiY = _DpiY;
	}
}

/// <summary>A run of page numbers, counted from one; both ends are included.</summary>
public sealed class PrintPageRange
{
	public PrintPageRange(int firstPage, int lastPage)
	{
		if (firstPage < 1)
			throw new ArgumentOutOfRangeException(nameof(firstPage), "Page numbers start at 1.");
		if (lastPage < firstPage)
			throw new ArgumentOutOfRangeException(nameof(lastPage), "The last page precedes the first.");
		FirstPageNumber = firstPage;
		LastPageNumber = lastPage;
	}

	public PrintPageRange(int page) : this(page, page)
	{
	}

	public int FirstPageNumber { get; }

	public int LastPageNumber { get; }
}

/// <summary>Which ways of choosing pages the print dialog offers.</summary>
public sealed class PrintPageRangeOptions
{
	internal PrintPageRangeOptions()
	{
	}

	public bool AllowAllPages { get; set; }

	public bool AllowCurrentPage { get; set; }

	public bool AllowCustomSetOfPages { get; set; }
}

/// <summary>The page the app is told about when it asks for a print ticket; only the shape exists here.</summary>
public sealed class PrintPageInfo
{
	public PrintPageInfo()
	{
	}

	public uint DpiX { get; set; }

	public uint DpiY { get; set; }

	public PrintMediaSize MediaSize { get; set; }

	public PrintOrientation Orientation { get; set; }

	public Size PageSize { get; set; }
}

/// <summary>The identifiers of the standard print options, for <c>DisplayedOptions</c> and <c>Options</c>.</summary>
public sealed class StandardPrintTaskOptions
{
	StandardPrintTaskOptions()
	{
	}

	public static string Binding => "JobBindAllDocuments";

	public static string Bordering => "PageBorderless";

	public static string Collation => "DocumentCollate";

	public static string ColorMode => "PageOutputColor";

	public static string Copies => "JobCopiesAllDocuments";

	public static string CustomPageRanges => "PageRanges";

	public static string Duplex => "JobDuplexAllDocumentsContiguously";

	public static string HolePunch => "JobHolePunch";

	public static string InputBin => "PageInputBin";

	public static string MediaSize => "PageMediaSize";

	public static string MediaType => "PageMediaType";

	public static string NUp => "JobNUpAllDocumentsContiguously";

	public static string Orientation => "PageOrientation";

	public static string PrintQuality => "PageOutputQuality";

	public static string Staple => "JobStapleAllDocuments";
}

/// <summary>What a print source is: an object that can produce the pages of a job.</summary>
public interface IPrintDocumentSource
{
}

public interface IPrintTaskOptionsCore
{
	PrintPageDescription GetPageDescription(uint jobPageNumber);
}

public interface IPrintTaskOptionsCoreUIConfiguration
{
	global::System.Collections.Generic.IList<string> DisplayedOptions { get; }
}

public interface IPrintTaskOptionsCoreProperties
{
	PrintBinding Binding { get; set; }

	PrintCollation Collation { get; set; }

	PrintColorMode ColorMode { get; set; }

	PrintDuplex Duplex { get; set; }

	PrintHolePunch HolePunch { get; set; }

	uint MaxCopies { get; }

	PrintMediaSize MediaSize { get; set; }

	PrintMediaType MediaType { get; set; }

	uint MinCopies { get; }

	uint NumberOfCopies { get; set; }

	PrintOrientation Orientation { get; set; }

	PrintQuality PrintQuality { get; set; }

	PrintStaple Staple { get; set; }
}
