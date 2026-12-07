using System;
using System.Text;

namespace System.Windows.Controls;

/// <summary>
/// Where a character of the text is drawn, and which character is at a point (consumed by the WinUI layer). A
/// single-line box measures a Pango layout of its text in the entry's font; a multi-line box asks the text view.
/// Coordinates are in the box, from its top left corner.
/// </summary>
public partial class TextBox
{
	const int PangoScaleUnits = 1024;

	/// <summary>
	/// The rectangle of the character at <paramref name="index"/> (zero wide at the end of the text) and the y of the
	/// baseline of its line. False before the box has a widget or when the index is outside the text.
	/// </summary>
	internal bool TryGetCharacterRect(int index, out Rect rect, out double baseline)
	{
		rect = default;
		baseline = 0;
		string text = Text ?? string.Empty;
		if (index < 0 || index > text.Length) return false;
		if (_entry != null)
		{
			using var layout = _entry.CreatePangoLayout(text);
			var pos = layout.IndexToPos(Encoding.UTF8.GetByteCount(text.Substring(0, index)));
			layout.GetPixelSize(out _, out int height);
			var origin = TextOrigin(layout, height, text);
			double left = origin.X + pos.X / (double)PangoScaleUnits;
			double width = pos.Width / (double)PangoScaleUnits;
			if (width < 0) { left += width; width = -width; }
			rect = new Rect(left, origin.Y + pos.Y / (double)PangoScaleUnits, width, height);
			baseline = origin.Y + layout.Baseline / (double)PangoScaleUnits;
			return true;
		}
		if (_textView != null)
		{
			var buffer = _textView.Buffer;
			var iter = buffer.GetIterAtOffset(CodePointCount(text, index));
			var location = _textView.GetIterLocation(iter);
			double width = 0;
			if (index < text.Length)
			{
				var next = iter;
				if (next.ForwardChar() && next.Line == iter.Line)
					width = _textView.GetIterLocation(next).X - location.X;
			}
			_textView.BufferToWindowCoords(Gtk.TextWindowType.Text, location.X, location.Y, out int x, out int y);
			var origin = ViewOrigin();
			using var sample = _textView.CreatePangoLayout("x");
			rect = new Rect(origin.X + x, origin.Y + y, Math.Max(0, width), location.Height);
			baseline = rect.Y + sample.Baseline / (double)PangoScaleUnits;
			return true;
		}
		return false;
	}

	/// <summary>The index of the character edge nearest to the point (in the box).</summary>
	internal bool TryGetCharacterIndex(Point point, out int index)
	{
		index = 0;
		string text = Text ?? string.Empty;
		if (_entry != null)
		{
			using var layout = _entry.CreatePangoLayout(text);
			layout.GetPixelSize(out _, out int height);
			var origin = TextOrigin(layout, height, text);
			layout.XyToIndex((int)Math.Round((point.X - origin.X) * PangoScaleUnits),
				(int)Math.Round((point.Y - origin.Y) * PangoScaleUnits), out int byteIndex, out int trailing);
			int chars = Encoding.UTF8.GetCharCount(Encoding.UTF8.GetBytes(text), 0, Math.Min(byteIndex, Encoding.UTF8.GetByteCount(text)));
			index = Math.Min(text.Length, chars + (trailing > 0 ? 1 : 0));
			return true;
		}
		if (_textView != null)
		{
			var origin = ViewOrigin();
			_textView.WindowToBufferCoords(Gtk.TextWindowType.Text, (int)Math.Round(point.X - origin.X),
				(int)Math.Round(point.Y - origin.Y), out int x, out int y);
			_textView.GetIterAtLocation(out var iter, x, y);
			index = Math.Min(text.Length, CharIndexOfCodePoints(text, iter.Offset));
			return true;
		}
		return false;
	}

	/// <summary>Scrolls a multi-line box so that the character is visible; false for a single-line box.</summary>
	internal bool ScrollToCharacter(int index)
	{
		string text = Text ?? string.Empty;
		if (_textView == null || index < 0 || index > text.Length) return false;
		var iter = _textView.Buffer.GetIterAtOffset(CodePointCount(text, index));
		_textView.ScrollToIter(iter, 0.0, false, 0.0, 0.0);
		return true;
	}

	// The top left of the layout of a single-line entry: its GtkText child, with the line centred vertically. A line
	// narrower than the child is placed by the entry's alignment. A wider one is scrolled by GTK to keep the caret in
	// view and GTK does not expose that offset, so it is estimated: the caret at the right edge, or none when it fits.
	Point TextOrigin(Pango.Layout layout, int layoutHeight, string text)
	{
		for (var child = _entry!.FirstChild; child != null; child = child.NextSibling)
		{
			if (child.CssName != "text") continue;
			if (!child.ComputeBounds(_entry, out var bounds)) break;
			layout.GetPixelSize(out int layoutWidth, out _);
			double dx;
			if (layoutWidth <= bounds.Width)
				dx = (bounds.Width - layoutWidth) * Convert.ToDouble(_entry.Alignment);
			else
			{
				int caret = Math.Min(Math.Max(_entry.Position, 0), CodePointCount(text, text.Length));
				int byteIndex = Encoding.UTF8.GetByteCount(text.Substring(0, CharIndexOfCodePoints(text, caret)));
				double caretX = layout.IndexToPos(byteIndex).X / (double)PangoScaleUnits;
				dx = -Math.Min(Math.Max(0, caretX - bounds.Width), layoutWidth - bounds.Width);
			}
			return new Point(bounds.X + dx, bounds.Y + Math.Max(0, (bounds.Height - layoutHeight) / 2));
		}
		return new Point(0, 0);
	}

	// The top left of the text window of a multi-line box, in the box.
	Point ViewOrigin()
	{
		if (_scrolled != null && _textView!.ComputeBounds(_scrolled, out var bounds))
			return new Point(bounds.X, bounds.Y);
		return new Point(0, 0);
	}

	static int CodePointCount(string text, int utf16Index)
	{
		int count = 0;
		for (int i = 0; i < utf16Index; i++)
			if (!char.IsLowSurrogate(text[i])) count++;
		return count;
	}

	static int CharIndexOfCodePoints(string text, int codePoints)
	{
		int i = 0;
		while (codePoints > 0 && i < text.Length)
		{
			i += char.IsHighSurrogate(text[i]) && i + 1 < text.Length ? 2 : 1;
			codePoints--;
		}
		return i;
	}
}
