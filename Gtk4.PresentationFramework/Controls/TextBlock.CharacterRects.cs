using System.Collections.Generic;

namespace System.Windows.Controls;

public partial class TextBlock
{
	/// <summary>
	/// The UTF-8 byte index of each character of the layout text, leaving out the directional marks the block adds in
	/// front of its lines, so that a character index counts what the content counts.
	/// </summary>
	List<int> LayoutCharacterStarts(string text)
	{
		var starts = new List<int>();
		int bytes = 0;
		for (int i = 0; i < text.Length; i += char.IsSurrogatePair(text, i) ? 2 : 1)
		{
			int length = char.IsSurrogatePair(text, i) ? 2 : 1;
			if (!IsDirectionalMark(text[i])) starts.Add(bytes);
			bytes += global::System.Text.Encoding.UTF8.GetByteCount(text.Substring(i, length));
		}
		return starts;
	}

	// Where the layout's origin sits in the block: the label's own position plus the layout offsets inside the label.
	void LayoutOrigin(out double x, out double y)
	{
		x = y = 0;
		if (_label.IsMapped && _label.ComputeBounds(Widget, out var origin))
		{
			x = origin.X;
			y = origin.Y;
		}
		_label.GetLayoutOffsets(out int dx, out int dy);
		x += dx;
		y += dy;
	}

	/// <summary>
	/// The rectangle of the character at <paramref name="index"/> of the displayed text, from the top left of the
	/// block (its width is zero at the end of the text). The index counts the characters of the layout text, not the
	/// directional marks the block adds in front of its lines.
	/// </summary>
	internal bool TryGetCharacterRect(int index, out Rect rect)
	{
		rect = default;
		if (_label == null) return false;
		var layout = _label.Layout;
		var starts = LayoutCharacterStarts(layout.Text);
		if (index < 0 || index > starts.Count) return false;
		double x, y, width, height;
		if (index < starts.Count)
		{
			var pos = layout.IndexToPos(starts[index]);
			x = pos.X; y = pos.Y; width = pos.Width; height = pos.Height;
		}
		else if (starts.Count > 0)
		{
			var pos = layout.IndexToPos(starts[starts.Count - 1]);
			x = pos.X + pos.Width; y = pos.Y; width = 0; height = pos.Height;
		}
		else
		{
			layout.GetPixelSize(out _, out int h);
			x = 0; y = 0; width = 0; height = h * (double)PangoScale;
		}
		LayoutOrigin(out double originX, out double originY);
		double left = originX + x / PangoScale, top = originY + y / PangoScale;
		double w = width / PangoScale, h2 = height / PangoScale;
		if (w < 0) { left += w; w = -w; }
		rect = new Rect(left, top, w, h2);
		return true;
	}

	/// <summary>The index of the character edge nearest to the point (from the top left of the block).</summary>
	internal bool TryGetCharacterIndex(Point point, out int index)
	{
		index = 0;
		if (_label == null) return false;
		var layout = _label.Layout;
		var starts = LayoutCharacterStarts(layout.Text);
		LayoutOrigin(out double originX, out double originY);
		int px = (int)Math.Round((point.X - originX) * PangoScale);
		int py = (int)Math.Round((point.Y - originY) * PangoScale);
		layout.XyToIndex(px, py, out int byteIndex, out int trailing);
		int found = starts.BinarySearch(byteIndex);
		if (found < 0) found = Math.Max(0, ~found - 1);
		index = Math.Min(starts.Count, found + (trailing > 0 ? 1 : 0));
		return starts.Count > 0;
	}

	static bool IsDirectionalMark(char c) => c == '\u200E' || c == '\u200F' || c == '\u061C'
		|| (c >= '\u2066' && c <= '\u2069') || (c >= '\u202A' && c <= '\u202E');
}
