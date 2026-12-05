using System;
using System.Collections.Generic;
using Windows.Foundation;

namespace Windows.Graphics.Printing;

/// <summary>
/// The settings of one print job. <see cref="GetPageDescription"/> answers from <see cref="MediaSize"/> and
/// <see cref="Orientation"/>; sizes the layer knows are the A and B ISO sizes, Letter, Legal, Executive, Tabloid and
/// Statement, and any other size (including <see cref="PrintMediaSize.Default"/>) is Letter. The imageable area is the
/// page less a quarter inch on every side, at 300 dpi.
/// </summary>
public sealed class PrintTaskOptions : IPrintTaskOptionsCore, IPrintTaskOptionsCoreProperties,
	IPrintTaskOptionsCoreUIConfiguration
{
	const double Margin = 24;

	internal PrintTaskOptions()
	{
		DisplayedOptions = new List<string>
		{
			StandardPrintTaskOptions.MediaSize,
			StandardPrintTaskOptions.Orientation,
			StandardPrintTaskOptions.Copies,
			StandardPrintTaskOptions.Collation,
		};
	}

	public PrintBinding Binding { get; set; }

	public PrintBordering Bordering { get; set; }

	public PrintCollation Collation { get; set; }

	public PrintColorMode ColorMode { get; set; }

	public IList<PrintPageRange> CustomPageRanges { get; } = new List<PrintPageRange>();

	public IList<string> DisplayedOptions { get; }

	public PrintDuplex Duplex { get; set; }

	public PrintHolePunch HolePunch { get; set; }

	public uint MaxCopies => 999;

	public PrintMediaSize MediaSize { get; set; }

	public PrintMediaType MediaType { get; set; }

	public uint MinCopies => 1;

	public uint NumberOfCopies { get; set; } = 1;

	public PrintOrientation Orientation { get; set; }

	public PrintPageRangeOptions PageRangeOptions { get; } = new PrintPageRangeOptions();

	public PrintQuality PrintQuality { get; set; }

	public PrintStaple Staple { get; set; }

	public PrintPageDescription GetPageDescription(uint jobPageNumber)
	{
		var (width, height) = PageSizeOf(MediaSize);
		if (Orientation == PrintOrientation.Landscape || Orientation == PrintOrientation.LandscapeFlipped)
		{
			double swap = width;
			width = height;
			height = swap;
		}
		return new PrintPageDescription(
			new Size(width, height),
			new Rect(Margin, Margin, Math.Max(0, width - 2 * Margin), Math.Max(0, height - 2 * Margin)),
			300, 300);
	}

	/// <summary>The upright size of a medium in device-independent pixels.</summary>
	internal static (double Width, double Height) PageSizeOf(PrintMediaSize size)
	{
		const double Dip = 96 / 25.4;
		switch (size)
		{
			case PrintMediaSize.IsoA3: return (297 * Dip, 420 * Dip);
			case PrintMediaSize.IsoA4: return (210 * Dip, 297 * Dip);
			case PrintMediaSize.IsoA5: return (148 * Dip, 210 * Dip);
			case PrintMediaSize.IsoA6: return (105 * Dip, 148 * Dip);
			case PrintMediaSize.IsoB4: return (250 * Dip, 353 * Dip);
			case PrintMediaSize.IsoB5Extra: return (201 * Dip, 276 * Dip);
			case PrintMediaSize.NorthAmericaLegal: return (8.5 * 96, 14 * 96);
			case PrintMediaSize.NorthAmericaExecutive: return (7.25 * 96, 10.5 * 96);
			case PrintMediaSize.NorthAmericaStatement: return (5.5 * 96, 8.5 * 96);
			case PrintMediaSize.NorthAmericaTabloid: return (11 * 96, 17 * 96);
			default: return (8.5 * 96, 11 * 96);
		}
	}

	/// <summary>Not supported: there is no print ticket on GTK.</summary>
	/// <exception cref="NotSupportedException">Always.</exception>
	public global::Windows.Storage.Streams.IRandomAccessStream GetPagePrintTicket(PrintPageInfo printPageInfo) =>
		throw new NotSupportedException("Print tickets are a Windows print subsystem feature.");
}
