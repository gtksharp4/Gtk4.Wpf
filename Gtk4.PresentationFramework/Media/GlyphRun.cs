using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Media;

/// <summary>
/// A sequence of glyphs from a single face and size, with their indices, advances and characters. Mirrors WPF
/// <c>GlyphRun</c>: the lists are stored as given and validated when the run is initialised.
/// </summary>
/// <remarks>
/// Gap: <c>BuildGeometry</c> and the caret-hit members (there is no <c>CharacterHit</c>) are not provided, and
/// <see cref="ComputeInkBoundingBox"/> is the alignment box. Glyph indices of a layer-created run are positions in
/// the face's coverage order (see <see cref="GlyphTypeface.CharacterToGlyphMap"/>), not font glyph ids.
/// </remarks>
public class GlyphRun : ISupportInitialize
{
	bool _initializing;
	bool _complete;
	GlyphTypeface? _glyphTypeface;
	float _pixelsPerDip = 1f;
	Point _baselineOrigin;
	double _emSize = 1;
	int _bidiLevel;
	bool _isSideways;
	IList<ushort> _glyphIndices = new List<ushort>();
	IList<double> _advanceWidths = new List<double>();
	IList<Point> _glyphOffsets = new List<Point>();
	IList<char> _characters = new List<char>();
	IList<ushort> _clusterMap = new List<ushort>();
	IList<bool> _caretStops = new List<bool>();

	/// <summary>Creates an empty run to initialise between <see cref="BeginInit"/> and <see cref="EndInit"/>.</summary>
	public GlyphRun()
	{
	}

	/// <summary>Creates an empty run for the given device scale.</summary>
	public GlyphRun(float pixelsPerDip) => _pixelsPerDip = pixelsPerDip;

	/// <summary>Creates a run from its parts.</summary>
	/// <exception cref="InvalidOperationException">The typeface is null or there are no glyph indices.</exception>
	/// <exception cref="ArgumentException">The advance widths or offsets do not match the glyph count.</exception>
	public GlyphRun(GlyphTypeface glyphTypeface, int bidiLevel, bool isSideways, double renderingEmSize,
		float pixelsPerDip, IList<ushort> glyphIndices, Point baselineOrigin, IList<double> advanceWidths,
		IList<Point>? glyphOffsets, IList<char>? characters, string? deviceFontName, IList<ushort>? clusterMap,
		IList<bool>? caretStops, XmlLanguage? language)
	{
		_glyphTypeface = glyphTypeface;
		_bidiLevel = bidiLevel;
		_isSideways = isSideways;
		_emSize = renderingEmSize;
		_pixelsPerDip = pixelsPerDip;
		_glyphIndices = glyphIndices;
		_baselineOrigin = baselineOrigin;
		_advanceWidths = advanceWidths;
		if (glyphOffsets != null) _glyphOffsets = glyphOffsets;
		if (characters != null) _characters = characters;
		DeviceFontName = deviceFontName;
		if (clusterMap != null) _clusterMap = clusterMap;
		if (caretStops != null) _caretStops = caretStops;
		Language = language ?? XmlLanguage.Empty;
		Validate();
	}

	/// <summary>The face the glyphs are taken from.</summary>
	public GlyphTypeface GlyphTypeface
	{
		get => _glyphTypeface!;
		set { CheckInit(); _glyphTypeface = value; }
	}

	/// <summary>The device scale the run was created for.</summary>
	public float PixelsPerDip
	{
		get => _pixelsPerDip;
		set { CheckInit(); _pixelsPerDip = value; }
	}

	/// <summary>The origin of the first glyph on its baseline.</summary>
	public Point BaselineOrigin
	{
		get => _baselineOrigin;
		set { CheckInit(); _baselineOrigin = value; }
	}

	/// <summary>The font size in device-independent units.</summary>
	public double FontRenderingEmSize
	{
		get => _emSize;
		set { CheckInit(); _emSize = value; }
	}

	/// <summary>The bidirectional embedding level.</summary>
	public int BidiLevel
	{
		get => _bidiLevel;
		set { CheckInit(); _bidiLevel = value; }
	}

	/// <summary>Whether the glyphs are rotated for vertical text.</summary>
	public bool IsSideways
	{
		get => _isSideways;
		set { CheckInit(); _isSideways = value; }
	}

	/// <summary>The glyph indices.</summary>
	public IList<ushort> GlyphIndices
	{
		get => _glyphIndices;
		set { CheckInit(); _glyphIndices = value; }
	}

	/// <summary>The advance width of each glyph.</summary>
	public IList<double> AdvanceWidths
	{
		get => _advanceWidths;
		set { CheckInit(); _advanceWidths = value; }
	}

	/// <summary>The offset of each glyph from its natural position.</summary>
	public IList<Point> GlyphOffsets
	{
		get => _glyphOffsets;
		set { CheckInit(); _glyphOffsets = value; }
	}

	/// <summary>The characters the glyphs represent.</summary>
	public IList<char> Characters
	{
		get => _characters;
		set { CheckInit(); _characters = value; }
	}

	/// <summary>The character-to-glyph cluster map.</summary>
	public IList<ushort> ClusterMap
	{
		get => _clusterMap;
		set { CheckInit(); _clusterMap = value; }
	}

	/// <summary>The caret stops.</summary>
	public IList<bool> CaretStops
	{
		get => _caretStops;
		set { CheckInit(); _caretStops = value; }
	}

	/// <summary>The language of the text.</summary>
	public XmlLanguage Language { get; set; } = XmlLanguage.Empty;

	/// <summary>The name of the device font, or null.</summary>
	public string? DeviceFontName { get; set; }

	/// <summary>Whether the run takes part in hit testing.</summary>
	public bool IsHitTestable => _glyphTypeface != null && _glyphIndices.Count > 0;

	/// <summary>The text of the run.</summary>
	internal string Text
	{
		get
		{
			var chars = new char[_characters.Count];
			_characters.CopyTo(chars, 0);
			return new string(chars);
		}
	}

	/// <summary>Starts initialisation.</summary>
	public void BeginInit() => _initializing = true;

	/// <summary>Ends initialisation and validates the run.</summary>
	/// <exception cref="InvalidOperationException">The run has no typeface or glyphs.</exception>
	/// <exception cref="ArgumentException">The advance widths or offsets do not match the glyph count.</exception>
	public void EndInit()
	{
		_initializing = false;
		Validate();
	}

	void Validate()
	{
		if (_glyphTypeface == null)
			throw new InvalidOperationException("The GlyphRun has no GlyphTypeface.");
		if (_glyphIndices.Count == 0)
			throw new InvalidOperationException("The GlyphRun has no glyph indices.");
		if (_advanceWidths.Count != _glyphIndices.Count)
			throw new ArgumentException("AdvanceWidths must have one entry per glyph index.");
		if (_glyphOffsets.Count != 0 && _glyphOffsets.Count != _glyphIndices.Count)
			throw new ArgumentException("GlyphOffsets must be empty or have one entry per glyph index.");
		_complete = true;
	}

	void CheckInit()
	{
		// A run built by a constructor is complete; WPF lets it change only between BeginInit and EndInit.
		if (_complete && !_initializing)
			throw new InvalidOperationException("The GlyphRun can be changed only between BeginInit and EndInit.");
	}

	/// <summary>The box from the line top to the line bottom, as wide as the summed advances.</summary>
	public Rect ComputeAlignmentBox()
	{
		if (_glyphTypeface == null) return Rect.Empty;
		double width = 0;
		foreach (double a in _advanceWidths) width += a;
		double top = _baselineOrigin.Y - _glyphTypeface.Baseline * _emSize;
		return new Rect(_baselineOrigin.X, top, width, _glyphTypeface.Height * _emSize);
	}

	/// <summary>The bounds of the painted glyphs; the layer returns the alignment box.</summary>
	public Rect ComputeInkBoundingBox() => ComputeAlignmentBox();

	/// <summary>
	/// Builds a run for <paramref name="text"/> in <paramref name="typeface"/> whose top-left (or baseline) is
	/// <paramref name="origin"/>, advancing by the measured width of each character. Returns null when GTK does not list the family.
	/// </summary>
	internal static GlyphRun? FromText(string text, Typeface typeface, double emSize, Point origin,
		bool originIsBaseline = false)
	{
		if (text.Length == 0 || !TryGetDrawnGlyphTypeface(typeface, out GlyphTypeface face))
			return null;
		var map = face.CharacterToGlyphMap;
		var indices = new List<ushort>(text.Length);
		var advances = new List<double>(text.Length);
		var widths = new Dictionary<char, double>();
		foreach (char c in text)
		{
			indices.Add(map.TryGetValue(c, out ushort g) ? g : (ushort)0);
			if (!widths.TryGetValue(c, out double w))
				widths[c] = w = new FormattedText(c.ToString(), CultureInfo.InvariantCulture,
					FlowDirection.LeftToRight, typeface, emSize, Brushes.Black, 1.0).Width;
			advances.Add(w);
		}
		var baselineOrigin = originIsBaseline ? origin : new Point(origin.X, origin.Y + face.Baseline * emSize);
		return new GlyphRun(face, 0, false, emSize, 1f, indices, baselineOrigin, advances, null,
			new List<char>(text), null, null, null, null);
	}

	// Text is drawn even when its family is not installed (WPF falls back, GTK substitutes), so a run of drawn text
	// uses the typeface's fallback family or the family GTK draws it with, as WPF's run carries the fallback face.
	static bool TryGetDrawnGlyphTypeface(Typeface typeface, out GlyphTypeface face)
	{
		if (typeface.TryGetGlyphTypeface(out face))
			return true;
		if (typeface.FallbackFontFamily is FontFamily fallback
			&& new Typeface(fallback, typeface.Style, typeface.Weight, typeface.Stretch).TryGetGlyphTypeface(out face))
			return true;
		string? drawn = GtkFontCatalog.DrawnFamily(typeface.FontFamily.Source, typeface.Style, typeface.Weight,
			typeface.Stretch);
		return drawn != null
			&& new Typeface(new FontFamily(drawn), typeface.Style, typeface.Weight, typeface.Stretch)
				.TryGetGlyphTypeface(out face);
	}
}
