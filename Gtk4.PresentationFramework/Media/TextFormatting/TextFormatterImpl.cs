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
		if (double.IsNaN(paragraphWidth) || paragraphWidth < 0)
			throw new ArgumentOutOfRangeException(nameof(paragraphWidth));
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
		public int WordLength;
		public bool Joins;     // continues into the next piece (a word split across runs)
		public double[]? Prefix;  // cached advance of the first i characters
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
	TextRunProperties? _firstProps;
	bool _truncated;
	int _length, _trailing, _newline, _cp;
	double _start, _width, _fullWidth, _height, _baseline, _textHeight, _available, _full, _trailingWidth;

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
		// A word that ends exactly at the end of its run: the next run's first characters continue it.
		public bool Continues;
		// A CR at the end of a run whose LF opens the next run.
		public TextRun? ExtraRun;
		public int ExtraLength;
	}

	// Pulls runs from the source on demand and cuts them into words (a word plus the spaces after it).
	sealed class TokenReader
	{
		readonly TextSource _source;
		int _cp;
		TextRun? _run, _extraRun;
		string _text = "";
		int _pos, _limit, _newlineLength, _extraLength;

		public TokenReader(TextSource source, int cp)
		{
			_source = source;
			_cp = cp;
		}

		static bool IsSpace(char c) => c == ' ' || c == '\t';

		// A CR ending a run and an LF opening the next one are one newline.
		void PeekLineFeed(int runLength)
		{
			_extraRun = null;
			_extraLength = 0;
			var next = _source.GetTextRun(_cp + runLength);
			if (next == null || next is TextEndOfLine || next is TextHidden || next.Length <= 0) return;
			if (next.CharacterBufferReference.Read(next.Length)[0] != '\n') return;
			_extraRun = next;
			_extraLength = 1;
		}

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
					var token = new Token
					{
						Run = _run,
						Text = _text.Substring(s, e - s),
						WordLength = word,
						Length = e - s,
						Continues = word == e - s && e == _text.Length,
					};
					_pos = e;
					_cp += e - s;
					return token;
				}
				if (_run != null && _newlineLength > 0)
				{
					var nl = new Token
					{
						Run = _run, Kind = TerminatorKind.Newline, Text = "", Length = _newlineLength,
						ExtraRun = _extraRun, ExtraLength = _extraLength,
					};
					_cp += _newlineLength + _extraLength;
					_newlineLength = 0;
					_extraRun = null;
					_extraLength = 0;
					_run = null;
					return nl;
				}
				var run = _source.GetTextRun(_cp)
					?? throw new InvalidOperationException("TextSource.GetTextRun returned null.");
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
					if (text[nlAt] == '\r' && nlAt + 1 == len) PeekLineFeed(len);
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
		TextRunProperties? terminatorProps = null;
		widest = 0;
		_cp = _first;
		Token? pending = null;
		var unit = new List<Token>();

		Token Read()
		{
			var next = pending ?? reader.Next();
			pending = null;
			return next;
		}

		while (true)
		{
			var t = Read();
			if (t.Kind != TerminatorKind.None || t.Hidden)
			{
				_length += t.Length;
				_cp += t.Length;
				AddSpan(t.Run, t.Length);
				if (t.Hidden) continue;
				_terminator = t.Kind;
				if (t.Kind == TerminatorKind.Newline)
				{
					_newline = t.Length;
					if (t.ExtraRun != null)
					{
						_length += t.ExtraLength;
						_cp += t.ExtraLength;
						_newline += t.ExtraLength;
						AddSpan(t.ExtraRun, t.ExtraLength);
					}
				}
				terminatorProps = t.Run.Properties;
				break;
			}

			// A word that ends at a run boundary continues into the next run: they form one break unit.
			unit.Clear();
			unit.Add(t);
			while (unit[unit.Count - 1].Continues)
			{
				var next = Read();
				if (next.Kind != TerminatorKind.None || next.Hidden)
				{
					pending = next;
					break;
				}
				unit.Add(next);
			}

			if (!AddUnit(unit, wrap, ref widest)) break;
		}

		if (_length <= 0) throw new InvalidOperationException("The line has no characters.");
		_fullWidth = _full;
		_width = Math.Max(0, _full - _trailingWidth);
		_metricsProps = _firstProps ?? terminatorProps ?? props.DefaultTextRunProperties;

		Justify();
		ComputeVerticalMetrics();
		_start = ComputeStart(indent);
	}

	// Adds a break unit (one word, possibly spanning runs) to the line; false when the line ends before or inside it.
	bool AddUnit(List<Token> unit, TextWrapping wrap, ref double widest)
	{
		int count = unit.Count;
		var words = new (double Width, double Ascent, double Descent, double Height)[count];
		var fulls = new double[count];
		double unitWidth = 0;
		for (int k = 0; k < count; k++)
		{
			var t = unit[k];
			var runProps = t.Run.Properties;
			string word = t.WordLength == t.Text.Length ? t.Text : t.Text.Substring(0, t.WordLength);
			words[k] = Measure(runProps, word);
			fulls[k] = t.WordLength == t.Text.Length ? words[k].Width : Measure(runProps, t.Text).Width;
			unitWidth += words[k].Width;
		}
		widest = Math.Max(widest, unitWidth);

		bool fits = wrap == TextWrapping.NoWrap || _full + unitWidth <= _available + Epsilon;
		if (!fits)
		{
			if (_pieces.Count > 0) return false;
			if (wrap == TextWrapping.Wrap)
			{
				AddCutUnit(unit, words, fulls);
				return false;
			}
		}

		for (int k = 0; k < count; k++)
			Append(unit[k], unit[k].Text, unit[k].Length, unit[k].WordLength, words[k].Width, fulls[k], words[k],
				k < count - 1);
		return true;
	}

	// A single word wider than the paragraph is cut at the last character that fits.
	void AddCutUnit(List<Token> unit, (double Width, double Ascent, double Descent, double Height)[] words,
		double[] fulls)
	{
		int count = unit.Count;
		for (int k = 0; k < count; k++)
		{
			var t = unit[k];
			var runProps = t.Run.Properties;
			double used = _full;
			if (used + words[k].Width <= _available + Epsilon || (used == 0 && t.WordLength <= 1))
			{
				Append(t, t.Text, t.Length, t.WordLength, words[k].Width, fulls[k], words[k], k < count - 1);
				continue;
			}

			_truncated = true;
			int n = used == 0 ? 1 : 0;
			while (n < t.WordLength - 1
				&& used + Measure(runProps, t.Text.Substring(0, n + 1)).Width <= _available + Epsilon)
				n++;
			if (n == 0) return;
			string part = t.Text.Substring(0, n);
			var pm = Measure(runProps, part);
			Append(t, part, n, n, pm.Width, pm.Width, pm, false);
			return;
		}
	}

	void Append(Token t, string text, int length, int wordLength, double wordWidth, double fullWidth,
		(double Width, double Ascent, double Descent, double Height) m, bool joins)
	{
		_pieces.Add(new Piece
		{
			Run = t.Run, Text = text, Cp = _cp, Length = length, WordLength = wordLength, Joins = joins,
			X = _full, Width = fullWidth, WordWidth = wordWidth,
			Ascent = m.Ascent, Descent = m.Descent, Height = m.Height,
		});
		_firstProps ??= t.Run.Properties;
		_full += fullWidth;
		if (wordLength > 0)
		{
			_trailingWidth = fullWidth - wordWidth;
			_trailing = length - wordLength;
		}
		else
		{
			_trailingWidth += fullWidth;
			_trailing += length;
		}
		_length += length;
		_cp += length;
		AddSpan(t.Run, length);
	}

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
	// A gap lies between two pieces unless the first one continues into the second (a word split across runs).
	void Justify()
	{
		if (_props.TextAlignment != TextAlignment.Justify || _terminator != TerminatorKind.None) return;
		if (double.IsInfinity(_available) || _width >= _available) return;
		int lastWord = -1, gaps = 0;
		for (int i = 0; i < _pieces.Count; i++)
			if (_pieces[i].WordLength > 0) lastWord = i;
		for (int i = 1; i <= lastWord; i++)
			if (!_pieces[i - 1].Joins) gaps++;
		if (gaps == 0) return;
		double gap = (_available - _width) / gaps;
		int before = 0;
		for (int i = 1; i < _pieces.Count; i++)
		{
			if (i <= lastWord && !_pieces[i - 1].Joins) before++;
			_pieces[i].X += gap * before;
		}
		_width = _available;
		_fullWidth = _available + _trailingWidth;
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
			// Under Justify a piece reaches the next one; the ink stops at the end of the last word.
			double right = i < _pieces.Count - 1 ? _pieces[i + 1].X : p.X + p.Width;
			double extent = Math.Max(0, right - p.X);
			double ink = Math.Max(0, Math.Min(right, _width) - p.X);
			if (props.BackgroundBrush != null)
				drawingContext.DrawRectangle(props.BackgroundBrush, null, new Rect(x, origin.Y, extent, _height));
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
			if (brush == null || width <= 0) continue;
			dc.DrawLine(DecorationPen(pen, brush, thickness), new Point(x, y + offset),
				new Point(x + width, y + offset));
		}
	}

	// A copy of the user pen (caps, join) at the scaled thickness, in the decoration brush.
	static Pen DecorationPen(Pen? pen, Brush brush, double thickness) => pen == null
		? new Pen(brush, thickness)
		: new Pen(brush, thickness)
		{
			StartLineCap = pen.StartLineCap, EndLineCap = pen.EndLineCap, DashCap = pen.DashCap,
			LineJoin = pen.LineJoin, MiterLimit = pen.MiterLimit,
		};

	// Distance from the line's start edge to the character at a text source index.
	double OffsetOf(int index)
	{
		foreach (var p in _pieces)
		{
			if (index < p.Cp + p.Length)
			{
				int into = Math.Max(0, index - p.Cp);
				if (into == 0) return p.X;
				if (p.Prefix == null)
				{
					p.Prefix = new double[p.Text.Length + 1];
					for (int k = 1; k < p.Prefix.Length; k++) p.Prefix[k] = double.NaN;
				}
				if (double.IsNaN(p.Prefix[into]))
					p.Prefix[into] = Measure(p.Run.Properties, p.Text.Substring(0, into)).Width;
				return p.X + p.Prefix[into];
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

	public override bool IsTruncated => _truncated;

	// Only a line that ends in a TextEndOfLine run carries a break; FormatLine ignores the previous break.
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
