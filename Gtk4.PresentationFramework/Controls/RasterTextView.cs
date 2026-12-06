using System.Collections.Generic;

namespace System.Windows.Controls;

/// <summary>
/// A <see cref="Gtk.TextView"/> whose text is painted through <see cref="WpfTextRaster"/> (see
/// <see cref="RasterEntry"/>): the glyphs are made transparent in CSS and each paragraph is drawn from a Pango layout
/// of the same text, width and font, at the position GTK reports for its first character. The stock rendering returns
/// for a selection, a justified, indented or spaced text, a right-to-left or very long text, and whenever a
/// paragraph's height differs from GTK's (the layouts do not break alike).
/// </summary>
[Gtk.CssName("textview")]
sealed class RasterTextView : Gtk.TextView
{
	const string RasterClass = "wpf-raster-text";
	const uint ProviderPriority = 800;
	const int PangoScale = 1024;
	const int MaxLength = 4000;

	readonly Func<Gdk.RGBA?> _foreground;
	Gtk.CssProvider? _provider;
	Gdk.RGBA _providerColor;
	bool _active;

	internal RasterTextView(Func<Gdk.RGBA?> foreground)
	{
		_foreground = foreground;
		Name = "GtkRasterTextView";
		Buffer.Changed += (_, _) => Sync();
		Buffer.AddNotification("has-selection", (_, _) => Sync());
		AddNotification("sensitive", (_, _) => Sync());
	}

	internal bool IsRastering => _active;

	/// <summary>Re-evaluates the raster after text tags were applied or removed (the raster draws no tags).</summary>
	internal void RefreshRaster() => Sync();

	readonly struct Paragraph
	{
		internal readonly Pango.Layout Layout;
		internal readonly int X, Y;

		internal Paragraph(Pango.Layout layout, int x, int y)
		{
			Layout = layout;
			X = x;
			Y = y;
		}
	}

	// The layouts GTK draws now, in window coordinates; null when the raster cannot reproduce them.
	List<Paragraph>? Mirror()
	{
		if (WpfTextRaster.StockOnly || ScaleFactor != 1 || Width <= 0 || Height <= 0 || Buffer.HasSelection ||
			Justification != Gtk.Justification.Left || Indent != 0 || PixelsAboveLines != 0 || PixelsBelowLines != 0 ||
			PixelsInsideWrap != 0 || Direction != Gtk.TextDirection.Ltr || Buffer.CharCount > MaxLength ||
			Buffer.TagTable.Size > 0)
			return null;
		var wrap = WrapMode switch
		{
			Gtk.WrapMode.None => (Pango.WrapMode?)null,
			Gtk.WrapMode.Char => Pango.WrapMode.Char,
			Gtk.WrapMode.Word => Pango.WrapMode.Word,
			_ => Pango.WrapMode.WordChar,
		};
		int wrapWidth = Math.Max(1, Width - LeftMargin - RightMargin);
		var paragraphs = new List<Paragraph>();
		var buffer = Buffer;
		var start = buffer.StartIter;
		do
		{
			var end = start;
			if (!end.EndsLine()) end.ForwardToLineEnd();
			var layout = CreatePangoLayout(buffer.GetText(start, end, false));
			if (wrap is { } mode)
			{
				layout.Width = wrapWidth * PangoScale;
				layout.Wrap = mode;
			}
			GetLineYrange(start, out _, out int lineHeight);
			layout.GetPixelSize(out _, out int height);
			if (Math.Abs(height - lineHeight) > 2) return null;
			var location = GetIterLocation(start);
			BufferToWindowCoords(Gtk.TextWindowType.Text, location.X, location.Y, out int x, out int y);
			paragraphs.Add(new Paragraph(layout, x, y));
		}
		while (start.ForwardLine());
		return paragraphs;
	}

	void Sync()
	{
		var color = _foreground();
		var mirror = color is { Alpha: > 0f } ? Mirror() : null;
		bool want = mirror != null;
		if (mirror != null) foreach (var paragraph in mirror) paragraph.Layout.Dispose();
		if (want == _active && (!want || ColorUnchanged(color!.Value))) return;
		_active = want;
		if (want)
		{
			var c = color!.Value;
			if (_provider == null)
			{
				_provider = new Gtk.CssProvider();
				StyleContext.AddProvider(_provider, ProviderPriority);
			}
			_provider.LoadFromData("textview." + RasterClass + ", textview." + RasterClass + " > text { color: transparent; background-color: transparent; background-image: none; " +
				"caret-color: rgba(" +
				(int)Math.Round(c.Red * 255) + ", " + (int)Math.Round(c.Green * 255) + ", " +
				(int)Math.Round(c.Blue * 255) + ", " + c.Alpha.ToString("0.###", Globalization.CultureInfo.InvariantCulture) +
				"); }");
			_providerColor = c;
			AddCssClass(RasterClass);
		}
		else
			RemoveCssClass(RasterClass);
		QueueDraw();
	}

	bool ColorUnchanged(Gdk.RGBA c) => c.Red == _providerColor.Red && c.Green == _providerColor.Green &&
		c.Blue == _providerColor.Blue && c.Alpha == _providerColor.Alpha;

	protected override void OnSnapshot(Gtk.Snapshot snapshot)
	{
		// The style of this frame is the one the last Sync applied; a stale state is corrected for the next frame.
		bool active = _active;
		Sync();
		if (active) PaintText(snapshot);
		base.OnSnapshot(snapshot);
	}

	void PaintText(Gtk.Snapshot snapshot)
	{
		var color = _foreground();
		var paragraphs = Mirror();
		if (color == null || paragraphs == null) return;
		int width = Width, height = Height;
		using (var clip = Graphene.Rect.Alloc())
		{
			clip.Init(0, 0, width, height);
			snapshot.PushClip(clip);
		}
		WpfTextRaster.Paint(snapshot, width, height, color.Value, WpfTextBackdrop.Resolve(this), cr =>
		{
			foreach (var paragraph in paragraphs)
			{
				cr.MoveTo(paragraph.X, paragraph.Y);
				Pango.CairoHelper.ShowLayout(cr, paragraph.Layout);
			}
		});
		snapshot.Pop();
		foreach (var paragraph in paragraphs) paragraph.Layout.Dispose();
	}
}
