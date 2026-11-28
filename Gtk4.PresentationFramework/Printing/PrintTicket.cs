using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace System.Printing;

/// <summary>A paper size, by name or by width and height in 1/96 inch units.</summary>
public sealed class PageMediaSize
{
	/// <summary>A named size; its dimensions are not looked up.</summary>
	public PageMediaSize(PageMediaSizeName pageMediaSizeName) => PageMediaSizeName = pageMediaSizeName;

	/// <summary>A named size with its dimensions.</summary>
	public PageMediaSize(PageMediaSizeName pageMediaSizeName, double? width, double? height)
	{
		PageMediaSizeName = pageMediaSizeName;
		Width = width;
		Height = height;
	}

	/// <summary>A custom size.</summary>
	public PageMediaSize(double width, double height)
	{
		Width = width;
		Height = height;
	}

	/// <summary>The size name, or null.</summary>
	public PageMediaSizeName? PageMediaSizeName { get; }

	/// <summary>The width, or null.</summary>
	public double? Width { get; }

	/// <summary>The height, or null.</summary>
	public double? Height { get; }
}

/// <summary>A print resolution, in dots per inch or by name.</summary>
public sealed class PageResolution
{
	/// <summary>A resolution in dots per inch.</summary>
	public PageResolution(int resolutionX, int resolutionY)
	{
		X = resolutionX;
		Y = resolutionY;
	}

	/// <summary>A named resolution.</summary>
	public PageResolution(PageQualitativeResolution qualitative) => QualitativeResolution = qualitative;

	/// <summary>A resolution with both.</summary>
	public PageResolution(int resolutionX, int resolutionY, PageQualitativeResolution qualitative)
	{
		X = resolutionX;
		Y = resolutionY;
		QualitativeResolution = qualitative;
	}

	/// <summary>Horizontal dots per inch, or null.</summary>
	public int? X { get; }

	/// <summary>Vertical dots per inch, or null.</summary>
	public int? Y { get; }

	/// <summary>The named resolution, or null.</summary>
	public PageQualitativeResolution? QualitativeResolution { get; }
}

/// <summary>
/// The settings of a print job, kept as data and stored as a Print Schema <c>PrintTicket</c> XML document. There is no
/// printer behind it here: <see cref="GetXmlStream"/> and the stream constructor round-trip the properties, they are
/// not validated against a device.
/// </summary>
/// <remarks>
/// Gap: only copy count, collation, duplexing, colour, orientation, page order, stapling, pages per sheet, media size,
/// resolution and scaling are modelled; other Print Schema features are ignored when read.
/// </remarks>
public sealed class PrintTicket : INotifyPropertyChanged
{
	/// <inheritdoc/>
	public event PropertyChangedEventHandler? PropertyChanged;

	void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
	{
		if (Equals(field, value))
			return;
		field = value;
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
	}

	const string Psf = "http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework";
	const string Psk = "http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords";
	const string Xsi = "http://www.w3.org/2001/XMLSchema-instance";
	const string Xsd = "http://www.w3.org/2001/XMLSchema";
	const double MicronsPerUnit = 25400.0 / 96.0;
	static readonly XNamespace PsfNs = Psf;
	static readonly XNamespace XsiNs = Xsi;

	/// <summary>An empty ticket.</summary>
	public PrintTicket()
	{
	}

	/// <summary>Reads a ticket from its XML.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="xmlStream"/> is null.</exception>
	/// <exception cref="FormatException">The stream is not a Print Schema PrintTicket.</exception>
	public PrintTicket(Stream xmlStream)
	{
		if (xmlStream == null) throw new ArgumentNullException(nameof(xmlStream));
		XDocument doc;
		try
		{
			doc = XDocument.Load(xmlStream);
		}
		catch (System.Xml.XmlException e)
		{
			throw new FormatException("The stream is not a PrintTicket.", e);
		}
		if (doc.Root == null || doc.Root.Name != PsfNs + "PrintTicket")
			throw new FormatException("The stream is not a PrintTicket.");
		Read(doc.Root);
	}

	/// <summary>The number of copies.</summary>
	public int? CopyCount
	{
		get => _copyCount;
		set => Set(ref _copyCount, value);
	}

	int? _copyCount;

	/// <summary>How copies are collated.</summary>
	public Collation? Collation
	{
		get => _collation;
		set => Set(ref _collation, value);
	}

	Collation? _collation;

	/// <summary>Single or double sided.</summary>
	public Duplexing? Duplexing
	{
		get => _duplexing;
		set => Set(ref _duplexing, value);
	}

	Duplexing? _duplexing;

	/// <summary>The colour mode.</summary>
	public OutputColor? OutputColor
	{
		get => _outputColor;
		set => Set(ref _outputColor, value);
	}

	OutputColor? _outputColor;

	/// <summary>The page orientation.</summary>
	public PageOrientation? PageOrientation
	{
		get => _pageOrientation;
		set => Set(ref _pageOrientation, value);
	}

	PageOrientation? _pageOrientation;

	/// <summary>The page order.</summary>
	public PageOrder? PageOrder
	{
		get => _pageOrder;
		set => Set(ref _pageOrder, value);
	}

	PageOrder? _pageOrder;

	/// <summary>The stapling.</summary>
	public Stapling? Stapling
	{
		get => _stapling;
		set => Set(ref _stapling, value);
	}

	Stapling? _stapling;

	/// <summary>Pages printed per sheet.</summary>
	public int? PagesPerSheet
	{
		get => _pagesPerSheet;
		set => Set(ref _pagesPerSheet, value);
	}

	int? _pagesPerSheet;

	/// <summary>The paper size.</summary>
	public PageMediaSize? PageMediaSize
	{
		get => _pageMediaSize;
		set => Set(ref _pageMediaSize, value);
	}

	PageMediaSize? _pageMediaSize;

	/// <summary>The resolution.</summary>
	public PageResolution? PageResolution
	{
		get => _pageResolution;
		set => Set(ref _pageResolution, value);
	}

	PageResolution? _pageResolution;

	/// <summary>The scale in percent.</summary>
	public int? PageScalingFactor
	{
		get => _pageScalingFactor;
		set => Set(ref _pageScalingFactor, value);
	}

	int? _pageScalingFactor;

	/// <summary>A copy with the same settings.</summary>
	public PrintTicket Clone()
	{
		using (var s = GetXmlStream())
			return new PrintTicket(s);
	}

	/// <summary>The ticket as an XML stream positioned at the start.</summary>
	public MemoryStream GetXmlStream()
	{
		var ms = new MemoryStream();
		SaveTo(ms);
		ms.Position = 0;
		return ms;
	}

	/// <summary>Writes the ticket XML to <paramref name="outStream"/>.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="outStream"/> is null.</exception>
	public void SaveTo(Stream outStream)
	{
		if (outStream == null) throw new ArgumentNullException(nameof(outStream));
		var settings = new System.Xml.XmlWriterSettings
		{
			Encoding = new System.Text.UTF8Encoding(false),
			CloseOutput = false,
			Indent = true,
		};
		using (var w = System.Xml.XmlWriter.Create(outStream, settings))
			ToXml().Save(w);
	}

	XDocument ToXml()
	{
		var root = new XElement(PsfNs + "PrintTicket", new XAttribute("version", "1"),
			new XAttribute(XNamespace.Xmlns + "psf", Psf), new XAttribute(XNamespace.Xmlns + "psk", Psk),
			new XAttribute(XNamespace.Xmlns + "xsi", Xsi), new XAttribute(XNamespace.Xmlns + "xsd", Xsd));
		AddEnum(root, "JobCollateAllDocuments", Collation, System.Printing.Collation.Unknown);
		AddEnum(root, "JobDuplexAllDocumentsContiguously", Duplexing, System.Printing.Duplexing.Unknown);
		AddEnum(root, "PageOutputColor", OutputColor, System.Printing.OutputColor.Unknown);
		AddEnum(root, "PageOrientation", PageOrientation, System.Printing.PageOrientation.Unknown);
		AddEnum(root, "JobPageOrder", PageOrder, System.Printing.PageOrder.Unknown);
		AddEnum(root, "JobStapleAllDocuments", Stapling, System.Printing.Stapling.Unknown);
		if (PagesPerSheet != null)
			root.Add(Feature("JobNUp", Option(null, Scored("PagesPerSheet", PagesPerSheet.Value))));
		if (PageMediaSize != null)
			root.Add(MediaSize(PageMediaSize));
		if (PageResolution != null)
			root.Add(Resolution(PageResolution));
		if (PageScalingFactor != null)
			root.Add(Feature("PageScaling", Option("CustomSquare")),
				Parameter("PageScalingScale", PageScalingFactor.Value));
		if (CopyCount != null)
			root.Add(Parameter("JobCopiesAllDocuments", CopyCount.Value));
		return new XDocument(root);
	}

	static void AddEnum<T>(XElement root, string feature, T? value, T unknown) where T : struct, Enum
	{
		if (value != null && !value.Value.Equals(unknown))
			root.Add(Feature(feature, Option(value.Value.ToString())));
	}

	static XElement Feature(string name, XElement option) =>
		new XElement(PsfNs + "Feature", new XAttribute("name", "psk:" + name), option);

	static XElement Option(string? name, params XElement[] properties)
	{
		var e = new XElement(PsfNs + "Option", properties);
		if (name != null)
			e.SetAttributeValue("name", "psk:" + name);
		return e;
	}

	static XElement Scored(string name, int value) =>
		new XElement(PsfNs + "ScoredProperty", new XAttribute("name", "psk:" + name), IntegerValue(value));

	static XElement Parameter(string name, int value) =>
		new XElement(PsfNs + "ParameterInit", new XAttribute("name", "psk:" + name), IntegerValue(value));

	static XElement IntegerValue(long value) =>
		new XElement(PsfNs + "Value", new XAttribute(XsiNs + "type", "xsd:integer"),
			value.ToString(CultureInfo.InvariantCulture));

	static XElement MediaSize(PageMediaSize size)
	{
		var name = size.PageMediaSizeName is { } n && n != PageMediaSizeName.Unknown ? n.ToString() : null;
		var props = new System.Collections.Generic.List<XElement>();
		if (size.Width is { } w)
			props.Add(Scored("MediaSizeWidth", (int)Math.Round(w * MicronsPerUnit)));
		if (size.Height is { } h)
			props.Add(Scored("MediaSizeHeight", (int)Math.Round(h * MicronsPerUnit)));
		return Feature("PageMediaSize", Option(name, props.ToArray()));
	}

	static XElement Resolution(PageResolution resolution)
	{
		var name = resolution.QualitativeResolution is { } q && q != PageQualitativeResolution.Unknown
			? q.ToString() : null;
		var props = new System.Collections.Generic.List<XElement>();
		if (resolution.X is { } x)
			props.Add(Scored("ResolutionX", x));
		if (resolution.Y is { } y)
			props.Add(Scored("ResolutionY", y));
		return Feature("PageResolution", Option(name, props.ToArray()));
	}

	void Read(XElement root)
	{
		foreach (var feature in root.Elements(PsfNs + "Feature"))
		{
			var option = feature.Element(PsfNs + "Option");
			if (option == null)
				continue;
			string optionName = Local((string?)option.Attribute("name"));
			switch (Local((string?)feature.Attribute("name")))
			{
				case "JobCollateAllDocuments": Collation = Parse<Collation>(optionName); break;
				case "JobDuplexAllDocumentsContiguously": Duplexing = Parse<Duplexing>(optionName); break;
				case "PageOutputColor": OutputColor = Parse<OutputColor>(optionName); break;
				case "PageOrientation": PageOrientation = Parse<PageOrientation>(optionName); break;
				case "JobPageOrder": PageOrder = Parse<PageOrder>(optionName); break;
				case "JobStapleAllDocuments": Stapling = Parse<Stapling>(optionName); break;
				case "JobNUp": PagesPerSheet = Integer(option, "PagesPerSheet"); break;
				case "PageMediaSize": PageMediaSize = ReadMediaSize(option, optionName); break;
				case "PageResolution": PageResolution = ReadResolution(option, optionName); break;
			}
		}
		foreach (var parameter in root.Elements(PsfNs + "ParameterInit"))
		{
			int? value = IntegerOf(parameter);
			switch (Local((string?)parameter.Attribute("name")))
			{
				case "JobCopiesAllDocuments": CopyCount = value; break;
				case "PageScalingScale": PageScalingFactor = value; break;
			}
		}
	}

	static PageMediaSize ReadMediaSize(XElement option, string name)
	{
		Enum.TryParse(name, out PageMediaSizeName parsed);
		double? w = Integer(option, "MediaSizeWidth") is { } mw ? mw / MicronsPerUnit : null;
		double? h = Integer(option, "MediaSizeHeight") is { } mh ? mh / MicronsPerUnit : null;
		if (parsed == PageMediaSizeName.Unknown && w != null && h != null)
			return new PageMediaSize(w.Value, h.Value);
		return new PageMediaSize(parsed, w, h);
	}

	static PageResolution ReadResolution(XElement option, string name)
	{
		Enum.TryParse(name, out PageQualitativeResolution parsed);
		int? x = Integer(option, "ResolutionX");
		int? y = Integer(option, "ResolutionY");
		if (x != null && y != null)
			return new PageResolution(x.Value, y.Value, parsed);
		return new PageResolution(parsed);
	}

	static string Local(string? keyword)
	{
		if (keyword == null)
			return string.Empty;
		int colon = keyword.IndexOf(':');
		return colon < 0 ? keyword : keyword.Substring(colon + 1);
	}

	static T? Parse<T>(string name) where T : struct, Enum =>
		Enum.TryParse(name, out T value) ? value : (T?)null;

	static int? Integer(XElement option, string property) =>
		IntegerOf(option.Elements(PsfNs + "ScoredProperty")
			.FirstOrDefault(e => Local((string?)e.Attribute("name")) == property));

	static int? IntegerOf(XElement? element) =>
		int.TryParse((string?)element?.Element(PsfNs + "Value"), NumberStyles.Integer,
			CultureInfo.InvariantCulture, out int value) ? value : (int?)null;
}
