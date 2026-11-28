using System.Collections.Generic;

namespace System.Windows.Media.TextFormatting;

/// <summary>Formats lines word by word with Cairo text metrics.</summary>
sealed class TextFormatterImpl : TextFormatter
{
	/// <summary>The formatting mode the formatter was created with.</summary>
	internal TextFormattingMode Mode { get; }

	internal TextFormatterImpl(TextFormattingMode mode) => Mode = mode;

	public override TextLine FormatLine(TextSource textSource, int firstCharIndex, double paragraphWidth,
		TextParagraphProperties paragraphProperties, TextLineBreak previousLineBreak) =>
		FormatLine(textSource, firstCharIndex, paragraphWidth, paragraphProperties, previousLineBreak, null!);

	public override TextLine FormatLine(TextSource textSource, int firstCharIndex, double paragraphWidth,
		TextParagraphProperties paragraphProperties, TextLineBreak previousLineBreak, TextRunCache textRunCache)
	{
		if (textSource == null) throw new ArgumentNullException(nameof(textSource));
		if (firstCharIndex < 0) throw new ArgumentOutOfRangeException(nameof(firstCharIndex));
		if (double.IsNaN(paragraphWidth) || paragraphWidth < 0) throw new ArgumentOutOfRangeException(nameof(paragraphWidth));
		if (paragraphProperties == null) throw new ArgumentNullException(nameof(paragraphProperties));
		return SimpleTextLine.Create(textSource, firstCharIndex, paragraphWidth, paragraphProperties, wrap: null, out _);
	}

	public override MinMaxParagraphWidth FormatMinMaxParagraphWidth(TextSource textSource, int firstCharIndex,
		TextParagraphProperties paragraphProperties) =>
		FormatMinMaxParagraphWidth(textSource, firstCharIndex, paragraphProperties, null!);

	public override MinMaxParagraphWidth FormatMinMaxParagraphWidth(TextSource textSource, int firstCharIndex,
		TextParagraphProperties paragraphProperties, TextRunCache textRunCache)
	{
		if (textSource == null) throw new ArgumentNullException(nameof(textSource));
		if (firstCharIndex < 0) throw new ArgumentOutOfRangeException(nameof(firstCharIndex));
		if (paragraphProperties == null) throw new ArgumentNullException(nameof(paragraphProperties));
		double min = 0, max = 0;
		int index = firstCharIndex;
		while (true)
		{
			var line = SimpleTextLine.Create(textSource, index, double.PositiveInfinity, paragraphProperties,
				TextWrapping.NoWrap, out double widest);
			min = Math.Max(min, widest);
			max = Math.Max(max, line.Width);
			index += line.Length;
			if (line.EndsParagraph || line.Length <= 0) break;
		}
		return new MinMaxParagraphWidth(min, max);
	}
}

/// <summary>A line laid out from word tokens; draws them through <see cref="DrawingContext.DrawText"/>.</summary>
sealed class SimpleTextLine : TextLine
{
	const double Epsilon = 1e-6;
	static readonly char[] NewlineChars = { '\r', '\n', (char)0x2028, (char)0x2029 };

	enum TerminatorKind { None, Newline, EndOfLine, EndOfParagraph }

	sealed class Piece
	{
		public TextRun Run = null!;
		public string Text = "";
		public int Cp;
		public int Length;
		public double X;
		public double Width;      // word plus trailing spaces
		public double WordWidth;  // word only
		public double Ascent, Descent, Height;
	}

	readonly TextSource _source;
	readonly int _first;
	readonly List<Piece> _pieces = new();
	readonly List<TextSpan<TextRun>> _spans = new();
	TextParagraphProperties _props = null!;
	TextRunProperties _metricsProps = null!;
	TerminatorKind _terminator;
	int _length, _trailing, _newline;
	double _start, _width, _fullWidth, _height, _baseline, _textHeight, _available;

	SimpleTextLine(TextSource source, int first, double pixelsPerDip) : base(pixelsPerDip)
	{
		_source = source;
		_first = first;
	}

	internal bool EndsParagraph => _terminator == TerminatorKind.EndOfParagraph;

	struct Token
	{
		public TextRun Run;
		public TerminatorKind Kind;
		public bool Hidden;
		public string Text;
		public int WordLength;
		public int Length;
	}

	// Pulls runs from the source on demand and cuts them into words (a word plus the spaces after it).
	sealed class TokenReader
	{
		readonly TextSource _source;
		int _cp;
		TextRun? _run;
		string _text = "";
		int _pos, _limit, _newlineLength;

		public TokenReader(TextSource source, int cp)
		{
			_source = source;
			_cp = cp;
		}

		static bool IsSpace(char c) => c == ' ' || c == '\t';

		public Token Next()
		{
			while (true)
			{
				if (_run != null && _pos < _limit)
				{
					int s = _pos, e = s;
					while (e < _limit && !IsSpace(_text[e])) e++;
					int word = e - s;
					while (e < _limit && IsSpace(_text[e])) e++;
					var token = new Token { Run = _run, Text = _text.Substring(s, e - s), WordLength = word, Length = e - s };
					_pos = e;
					_cp += e - s;
					return token;
				}
				if (_run != null && _newlineLength > 0)
				{
					var nl = new Token { Run = _run, Kind = TerminatorKind.Newline, Text = "", Length = _newlineLength };
					_cp += _newlineLength;
					_newlineLength = 0;
					_run = null;
					return nl;
				}
				var run = _source.GetTextRun(_cp) ?? throw new InvalidOperationException("TextSource.GetTextRun returned null.");
				int len = run.Length;
				if (len <= 0) throw new InvalidOperationException("A text run must have a positive Length.");
				if (run is TextEndOfLine)
				{
					_cp += len;
					return new Token
					{
						Run = run,
						Kind = run is TextEndOfParagraph ? TerminatorKind.EndOfParagraph : TerminatorKind.EndOfLine,
						Text = "",
						Length = len,
					};
				}
				if (run is TextHidden)
				{
					_cp += len;
					return new Token { Run = run, Hidden = true, Text = "", Length = len };
				}
				string text = run.CharacterBufferReference.Read(len);
				int nlAt = text.IndexOfAny(NewlineChars);
				_run = run;
				_text = text;
				_pos = 0;
				if (nlAt >= 0)
				{
					_limit = nlAt;
					_newlineLength = text[nlAt] == '\r' && nlAt + 1 < len && text[nlAt + 1] == '\n' ? 2 : 1;
				}
				else
				{
					_limit = len;
					_newlineLength = 0;
				}
			}
		}
	}

	static (double Width, double Ascent, double Descent, double Height) Measure(TextRunProperties p, string text) =>
		FormattedTextMetrics.MeasureExtents(ToFormattedText(p, text));

	static FormattedText ToFormattedText(TextRunProperties p, string text) =>
		new FormattedText(text, p.CultureInfo ?? Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
			p.Typeface, p.FontRenderingEmSize, p.ForegroundBrush, p.PixelsPerDip);

	/// <summary>
	/// Lays out the line that starts at <paramref name="first"/>. <paramref name="wrap"/> overrides the paragraph's
	/// wrapping; <paramref name="widestWord"/> is the widest unbreakable unit seen.
	/// </summary>
	internal static SimpleTextLine Create(TextSource source, int first, double paragraphWidth,
		TextParagraphProperties props, TextWrapping? wrap, out double widestWord)
	{
		var line = new SimpleTextLine(source, first, source.PixelsPerDip) { _props = props };
		line.Layout(paragraphWidth, wrap ?? props.TextWrapping, out widestWord);
		return line;
	}

	void Layout(double paragraphWidth, TextWrapping wrap, out double widest)
	{
		var props = _props;
		double indent = (props.FirstLineInParagraph ? props.Indent : 0) + props.ParagraphIndent;
		_available = double.IsInfinity(paragraphWidth) ? double.PositiveInfinity : Math.Max(0, paragraphWidth - indent);
		var reader = new TokenReader(_source, _first);
		TextRunProperties? firstProps = null, terminatorProps = null;
		double full = 0, lastTrailing = 0;
		widest = 0;
		int cp = _first;

		while (true)
		{
			var t = reader.Next();
			if (t.Kind != TerminatorKind.None || t.Hidden)
			{
				_length += t.Length;
				cp += t.Length;
				AddSpan(t.Run, t.Length);
				if (t.Hidden) continue;
				_terminator = t.Kind;
				if (t.Kind == TerminatorKind.Newline) _newline = t.Length;
				terminatorProps = t.Run.Properties;
				break;
			}

			var runProps = t.Run.Properties;
			string word = t.WordLength == t.Text.Length ? t.Text : t.Text.Substring(0, t.WordLength);
			var ww = Measure(runProps, word);
			double wordWidth = ww.Width;
			double fullWidth = t.WordLength == t.Text.Length ? wordWidth : Measure(runProps, t.Text).Width;
			widest = Math.Max(widest, wordWidth);

			bool fits = wrap == TextWrapping.NoWrap || full + wordWidth <= _available + Epsilon;
			if (!fits)
			{
				if (_pieces.Count > 0) break;
				if (wrap == TextWrapping.Wrap && t.WordLength > 1)
				{
					// A single word wider than the paragraph is cut at the last character that fits.
					int n = 1;
					while (n < t.WordLength - 1 && Measure(runProps, t.Text.Substring(0, n + 1)).Width <= _available + Epsilon)
						n++;
					string part = t.Text.Substring(0, n);
					var pm = Measure(runProps, part);
					AddPiece(t.Run, part, cp, n, 0, pm.Width, pm.Width, pm);
					full = pm.Width;
					lastTrailing = 0;
					_length += n;
					AddSpan(t.Run, n);
					firstProps ??= runProps;
					break;
				}
			}

			AddPiece(t.Run, t.Text, cp, t.Length, full, fullWidth, wordWidth, ww);
			firstProps ??= runProps;
			full += fullWidth;
			lastTrailing = fullWidth - wordWidth;
			_trailing = t.Length - t.WordLength;
			_length += t.Length;
			cp += t.Length;
			AddSpan(t.Run, t.Length);
		}

		if (_length <= 0) throw new InvalidOperationException("The line has no characters.");
		_fullWidth = full;
		_width = Math.Max(0, full - lastTrailing);
		_metricsProps = firstProps ?? terminatorProps ?? props.DefaultTextRunProperties;

		Justify();
		ComputeVerticalMetrics();
		_start = ComputeStart(indent);

	}

	void AddPiece(TextRun run, string text, int cp, int length, double x, double width, double wordWidth,
		(double Width, double Ascent, double Descent, double Height) m) =>
		_pieces.Add(new Piece
		{
			Run = run, Text = text, Cp = cp, Length = length, X = x, Width = width, WordWidth = wordWidth,
			Ascent = m.Ascent, Descent = m.Descent, Height = m.Height,
		});

	void AddSpan(TextRun run, int length)
	{
		if (_spans.Count > 0 && ReferenceEquals(_spans[_spans.Count - 1].Value, run))
		{
			var last = _spans[_spans.Count - 1];
			_spans[_spans.Count - 1] = new TextSpan<TextRun>(last.Length + length, run);
		}
		else
		{
			_spans.Add(new TextSpan<TextRun>(length, run));
		}
	}

	// A wrapped line of a justified paragraph is stretched to the paragraph width by widening its word gaps.
	void Justify()
	{
		if (_props.TextAlignment != TextAlignment.Justify || _terminator != TerminatorKind.None) return;
		if (_pieces.Count < 2 || double.IsInfinity(_available) || _width >= _available) return;
		double gap = (_available - _width) / (_pieces.Count - 1);
		for (int i = 1; i < _pieces.Count; i++) _pieces[i].X += gap * i;
		_width = _available;
		_fullWidth = _available;
	}

	void ComputeVerticalMetrics()
	{
		double ascent = 0, descent = 0, height = 0;
		foreach (var p in _pieces)
		{
			ascent = Math.Max(ascent, p.Ascent);
			descent = Math.Max(descent, p.Descent);
			height = Math.Max(height, p.Height);
		}
		if (_pieces.Count == 0)
		{
			var m = Measure(_metricsProps, "");
			ascent = m.Ascent;
			descent = m.Descent;
			height = m.Height;
		}
		_textHeight = height;
		double lineHeight = _props.LineHeight;
		if (lineHeight > 0)
		{
			_height = lineHeight;
			_baseline = ascent + descent > 0 ? lineHeight * ascent / (ascent + descent) : lineHeight;
		}
		else
		{
			_height = height;
			_baseline = ascent + (height - ascent - descent) / 2;
		}
	}

	double ComputeStart(double indent)
	{
		double slack = double.IsInfinity(_available) ? 0 : Math.Max(0, _available - _width);
		return _props.TextAlignment switch
		{
			TextAlignment.Right => indent + slack,
			TextAlignment.Center => indent + slack / 2,
			_ => indent,
		};
	}

	public override void Dispose() { }

	public override void Draw(DrawingContext drawingContext, Point origin, InvertAxes inversion)
	{
		if (drawingContext == null) throw new ArgumentNullException(nameof(drawingContext));
		if (inversion != InvertAxes.None)
			throw new NotSupportedException("Inverted text lines are not supported.");
		for (int i = 0; i < _pieces.Count; i++)
		{
			var p = _pieces[i];
			var props = p.Run.Properties;
			double x = origin.X + _start + p.X;
			double top = origin.Y + _baseline - p.Ascent;
			double ink = i == _pieces.Count - 1 ? p.WordWidth : p.Width;
			if (props.BackgroundBrush != null)
				drawingContext.DrawRectangle(props.BackgroundBrush, null, new Rect(x, origin.Y, p.Width, _height));
			if (props.ForegroundBrush != null)
				drawingContext.DrawText(ToFormattedText(props, p.Text), new Point(x, top));
			DrawDecorations(drawingContext, props, x, ink, origin.Y + _baseline, p);
		}
	}

	static void DrawDecorations(DrawingContext dc, TextRunProperties props, double x, double width, double baselineY,
		Piece p)
	{
		var decorations = props.TextDecorations;
		if (decorations == null) return;
		foreach (var d in decorations)
		{
			double y = d.Location switch
			{
				TextDecorationLocation.Underline => baselineY + p.Descent * 0.4,
				TextDecorationLocation.Strikethrough => baselineY - p.Ascent * 0.3,
				TextDecorationLocation.OverLine => baselineY - p.Ascent,
				_ => baselineY,
			};
			var pen = d.Pen;
			double em = props.FontRenderingEmSize;
			double thickness = pen == null ? Math.Max(1, em / 16) : pen.Thickness * (d.PenThicknessUnit switch
			{
				TextDecorationUnit.FontRecommended => Math.Max(1, em / 16),
				TextDecorationUnit.FontRenderingEmSize => em,
				_ => 1,
			});
			double offset = d.PenOffset * (d.PenOffsetUnit switch
			{
				TextDecorationUnit.FontRecommended => 1,
				TextDecorationUnit.FontRenderingEmSize => em,
				_ => 1,
			});
			var brush = pen?.Brush ?? props.ForegroundBrush;
			if (brush == null) continue;
			dc.DrawLine(new Pen(brush, thickness), new Point(x, y + offset), new Point(x + width, y + offset));
		}
	}

	// Distance from the line's start edge to the character at a text source index.
	double OffsetOf(int index)
	{
		foreach (var p in _pieces)
		{
			if (index < p.Cp + p.Length)
			{
				int into = Math.Max(0, index - p.Cp);
				return into == 0 ? p.X : p.X + Measure(p.Run.Properties, p.Text.Substring(0, into)).Width;
			}
		}
		return _fullWidth;
	}

	public override CharacterHit GetCharacterHitFromDistance(double distance)
	{
		double d = distance - _start;
		int end = _first + _length - _newline;
		if (_pieces.Count == 0 || d <= 0) return new CharacterHit(_first, 0);
		for (int i = _first; i < end; i++)
		{
			double left = OffsetOf(i), right = OffsetOf(i + 1);
			if (d < right)
				return d - left < (right - left) / 2 ? new CharacterHit(i, 0) : new CharacterHit(i, 1);
		}
		return new CharacterHit(Math.Max(_first, end - 1), 1);
	}

	public override double GetDistanceFromCharacterHit(CharacterHit characterHit) =>
		_start + OffsetOf(characterHit.FirstCharacterIndex + characterHit.TrailingLength);

	public override CharacterHit GetNextCaretCharacterHit(CharacterHit characterHit)
	{
		int pos = characterHit.FirstCharacterIndex + characterHit.TrailingLength;
		return pos >= _first + _length - _newline ? characterHit : new CharacterHit(pos, 1);
	}

	public override CharacterHit GetPreviousCaretCharacterHit(CharacterHit characterHit)
	{
		int pos = characterHit.FirstCharacterIndex + characterHit.TrailingLength;
		if (pos <= _first) return characterHit;
		return pos - 1 == _first ? new CharacterHit(_first, 0) : new CharacterHit(pos - 2, 1);
	}

	public override CharacterHit GetBackspaceCaretCharacterHit(CharacterHit characterHit) =>
		GetPreviousCaretCharacterHit(characterHit);

	public override IList<TextBounds> GetTextBounds(int firstTextSourceCharacterIndex, int textLength)
	{
		if (textLength == 0) throw new ArgumentOutOfRangeException(nameof(textLength));
		int from = Math.Max(firstTextSourceCharacterIndex, _first);
		int to = Math.Min(firstTextSourceCharacterIndex + textLength, _first + _length);
		var result = new List<TextBounds>();
		if (to <= from) return result;
		var runs = new List<TextRunBounds>();
		foreach (var p in _pieces)
		{
			int a = Math.Max(from, p.Cp), b = Math.Min(to, p.Cp + p.Length);
			if (b <= a) continue;
			double x0 = _start + OffsetOf(a), x1 = _start + OffsetOf(b);
			runs.Add(new TextRunBounds(new Rect(x0, 0, x1 - x0, _height), a, b, p.Run));
		}
		double left = _start + OffsetOf(from), right = _start + OffsetOf(to);
		result.Add(new TextBounds(new Rect(left, 0, right - left, _height), FlowDirection.LeftToRight, runs));
		return result;
	}

	public override IList<TextSpan<TextRun>> GetTextRunSpans() => new List<TextSpan<TextRun>>(_spans);

	public override bool HasOverflowed => !double.IsInfinity(_available) && _width > _available + Epsilon;

	public override bool HasCollapsed => false;

	public override TextLineBreak GetTextLineBreak() =>
		_terminator == TerminatorKind.EndOfLine ? new TextLineBreak() : null!;

	public override int Length => _length;

	public override int TrailingWhitespaceLength => _trailing;

	public override int DependentLength => 0;

	public override int NewlineLength => _newline;

	public override double Start => _start;

	public override double Width => _width;

	public override double WidthIncludingTrailingWhitespace => _fullWidth;

	public override double Height => _height;

	public override double TextHeight => _textHeight;

	public override double Extent => _textHeight;

	public override double Baseline => _baseline;

	public override double TextBaseline => _baseline;

	public override double MarkerBaseline => 0;

	public override double MarkerHeight => 0;

	public override double OverhangLeading => 0;

	public override double OverhangTrailing => 0;

	public override double OverhangAfter => 0;
}
