using System;
using System.Collections.Generic;
using Microsoft.UI.Text;
using global::Windows.UI.Text;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Internal;

/// <summary>
/// Draws the formats of a <see cref="TextFormatStore"/> on the text view of the editor of a RichEditBox: one
/// <see cref="Gtk.TextTag"/> per run of characters with the same character format and one per run of paragraphs with
/// the same paragraph format, rebuilt whenever a format or the text changes. A single-line editor (an Entry) has no text
/// view; its formats are kept but never drawn (the editor widget is chosen once, at creation).
/// </summary>
sealed class RichEditTagger
{
	const double PointToPixel = 0.75;
	const int PangoScale = 1024;
	const double ScriptScale = 0.65;
	static readonly global::Windows.UI.Color LinkColor = global::Windows.UI.Color.FromArgb(255, 0, 103, 192);

	readonly WpfC.TextBox _box;
	readonly TextFormatStore _store;
	readonly List<Gtk.TextTag> _tags = new List<Gtk.TextTag>();
	bool _applying;

	internal RichEditTagger(WpfC.TextBox box, TextFormatStore store)
	{
		_box = box;
		_store = store;
		_store.Changed += Apply;
		_box.FormatViewSynced += Apply;
	}

	/// <summary>The tags now on the text, in the order of their priority (last wins).</summary>
	internal IReadOnlyList<Gtk.TextTag> Tags => _tags;

	internal void Apply()
	{
		var view = _box.FormatView;
		if (view == null || _applying)
			return;
		_applying = true;
		try
		{
			var buffer = view.Buffer;
			foreach (var tag in _tags)
				buffer.TagTable.Remove(tag);
			_tags.Clear();
			int length = buffer.CharCount;
			float baseSize = _store.ResolvedDefaultChar().Size ?? 14f;
			foreach (var (start, count, attr) in _store.CharRuns())
				Add(buffer, start, count, length, CharTag(attr, baseSize));
			foreach (var (start, count, attr) in _store.ParaRuns())
				Add(buffer, start, count, length, ParagraphTag(attr));
			_box.RefreshFormatView();
		}
		finally
		{
			_applying = false;
		}
	}

	void Add(Gtk.TextBuffer buffer, int start, int count, int length, Gtk.TextTag? tag)
	{
		if (tag == null || start >= length)
			return;
		buffer.TagTable.Add(tag);
		_tags.Add(tag);
		var from = buffer.GetIterAtOffset(start);
		var to = buffer.GetIterAtOffset(Math.Min(length, start + count));
		buffer.ApplyTag(tag, from, to);
	}

	static Gdk.RGBA Rgba(global::Windows.UI.Color c) =>
		new Gdk.RGBA { Red = c.R / 255f, Green = c.G / 255f, Blue = c.B / 255f, Alpha = c.A / 255f };

	static int PangoUnits(double pixels) => (int)Math.Round(pixels * PangoScale);

	static global::Pango.Underline? UnderlineOf(UnderlineType type) => type switch
	{
		UnderlineType.None => global::Pango.Underline.None,
		UnderlineType.Double or UnderlineType.DoubleWave => global::Pango.Underline.Double,
		UnderlineType.Wave or UnderlineType.HeavyWave => global::Pango.Underline.Error,
		UnderlineType.Undefined => (global::Pango.Underline?)null,
		_ => global::Pango.Underline.Single,
	};

	static global::Pango.Stretch? StretchOf(FontStretch stretch) => stretch switch
	{
		FontStretch.UltraCondensed => global::Pango.Stretch.UltraCondensed,
		FontStretch.ExtraCondensed => global::Pango.Stretch.ExtraCondensed,
		FontStretch.Condensed => global::Pango.Stretch.Condensed,
		FontStretch.SemiCondensed => global::Pango.Stretch.SemiCondensed,
		FontStretch.Normal => global::Pango.Stretch.Normal,
		FontStretch.SemiExpanded => global::Pango.Stretch.SemiExpanded,
		FontStretch.Expanded => global::Pango.Stretch.Expanded,
		FontStretch.ExtraExpanded => global::Pango.Stretch.ExtraExpanded,
		FontStretch.UltraExpanded => global::Pango.Stretch.UltraExpanded,
		_ => (global::Pango.Stretch?)null,
	};

	/// <summary>
	/// The tag of a character format: weight, style, stretch, underline (single for the dotted and dashed kinds, double,
	/// and the wavy ones as a squiggle), strikethrough, size, family, colours, letter spacing, rise, hidden, small caps and
	/// (GTK 4.16 and later) all caps. A link is underlined and blue. Outline, ProtectedText, Kerning, LanguageTag and
	/// TextScript are not drawn.
	/// </summary>
	static Gtk.TextTag? CharTag(CharAttr a, float baseSize)
	{
		var tag = new Gtk.TextTag(null);
		bool any = false;
		if (a.Weight is int weight)
		{
			tag.Weight = (global::Pango.Weight)weight;
			any = true;
		}
		if (a.Style is global::Windows.UI.Text.FontStyle style)
		{
			tag.Style = style == global::Windows.UI.Text.FontStyle.Italic ? global::Pango.Style.Italic
				: style == global::Windows.UI.Text.FontStyle.Oblique ? global::Pango.Style.Oblique : global::Pango.Style.Normal;
			any = true;
		}
		if (a.Stretch is FontStretch fs && StretchOf(fs) is global::Pango.Stretch stretch)
		{
			tag.Stretch = stretch;
			any = true;
		}
		if (a.Underline is UnderlineType ut && UnderlineOf(ut) is global::Pango.Underline underline)
		{
			tag.Underline = underline;
			any = true;
		}
		if (a.Strikethrough is bool strike)
		{
			tag.Strikethrough = strike;
			any = true;
		}
		bool sub = a.Subscript == true, super = a.Superscript == true;
		if (sub || super)
		{
			tag.Scale = ScriptScale;
			any = true;
		}
		float? size = a.Size;
		if (size is float s)
		{
			tag.SizePoints = s * PointToPixel;
			any = true;
		}
		double rise = a.Position ?? 0f;
		double basis = size ?? baseSize;
		if (super)
			rise += basis * 0.35 / PointToPixel;
		else if (sub)
			rise -= basis * 0.15 / PointToPixel;
		if (rise != 0)
		{
			tag.Rise = PangoUnits(rise);
			any = true;
		}
		if (!string.IsNullOrEmpty(a.Name))
		{
			tag.Family = a.Name;
			any = true;
		}
		if (a.Foreground is global::Windows.UI.Color fg)
		{
			tag.ForegroundRgba = Rgba(fg);
			any = true;
		}
		if (a.Background is global::Windows.UI.Color bg)
		{
			tag.BackgroundRgba = Rgba(bg);
			any = true;
		}
		if (a.Spacing is float spacing && spacing != 0)
		{
			tag.LetterSpacing = PangoUnits(spacing);
			any = true;
		}
		if (a.Hidden is bool hidden)
		{
			tag.Invisible = hidden;
			any = true;
		}
		if (a.SmallCaps == true)
		{
			tag.Variant = global::Pango.Variant.SmallCaps;
			any = true;
		}
		if (a.AllCaps == true && (Gtk.Global.MajorVersion > 4 || Gtk.Global.MinorVersion >= 16))
		{
			tag.TextTransform = global::Pango.TextTransform.Uppercase;
			any = true;
		}
		if (!string.IsNullOrEmpty(a.Link))
		{
			// A link looks like one: underlined, in the hyperlink colour, unless the format says otherwise.
			if (a.Underline == null)
				tag.Underline = global::Pango.Underline.Single;
			if (a.Foreground == null)
				tag.ForegroundRgba = Rgba(LinkColor);
			any = true;
		}
		return any ? tag : null;
	}

	/// <summary>
	/// The tag of a paragraph format: alignment, the left and right margins (the first line is moved by FirstLineIndent
	/// from LeftIndent), space above and below, and the line height of the multiple, percent and fixed-factor rules.
	/// </summary>
	static Gtk.TextTag? ParagraphTag(ParaAttr a)
	{
		var tag = new Gtk.TextTag(null);
		bool any = false;
		if (a.Alignment is ParagraphAlignment alignment && alignment != ParagraphAlignment.Undefined)
		{
			tag.Justification = alignment switch
			{
				ParagraphAlignment.Center => Gtk.Justification.Center,
				ParagraphAlignment.Right => Gtk.Justification.Right,
				ParagraphAlignment.Justify => Gtk.Justification.Fill,
				_ => Gtk.Justification.Left,
			};
			any = true;
		}
		if (a.LeftIndent is float left)
		{
			tag.LeftMargin = (int)Math.Round(left);
			any = true;
		}
		if (a.FirstLineIndent is float first && first != 0)
		{
			tag.Indent = (int)Math.Round(first);
			any = true;
		}
		if (a.RightIndent is float right)
		{
			tag.RightMargin = (int)Math.Round(right);
			any = true;
		}
		if (a.SpaceBefore is float before)
		{
			tag.PixelsAboveLines = (int)Math.Round(before);
			any = true;
		}
		if (a.SpaceAfter is float after)
		{
			tag.PixelsBelowLines = (int)Math.Round(after);
			any = true;
		}
		float? height = a.LineSpacingRule switch
		{
			LineSpacingRule.OneAndHalf => 1.5f,
			LineSpacingRule.Double => 2f,
			LineSpacingRule.Multiple when a.LineSpacing is float lines && lines > 0 => lines,
			LineSpacingRule.Percent when a.LineSpacing is float percent && percent > 0 => percent / 100f,
			_ => null,
		};
		if (height is float multiplier)
		{
			tag.LineHeight = multiplier;
			any = true;
		}
		return any ? tag : null;
	}
}
