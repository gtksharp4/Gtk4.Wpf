namespace System.Windows.Controls;

/// <summary>
/// A <see cref="Gtk.Entry"/> whose text (and placeholder) is painted through <see cref="WpfTextRaster"/>: WPF's
/// ClearType over the box's opaque fill, or its corrected greyscale. GTK keeps no public handle on GtkText's layout,
/// so while the raster is active the glyphs are made transparent in CSS (the caret keeps its colour) and a layout of
/// the same text, font and offsets is painted underneath the caret. The stock rendering returns whenever the raster
/// cannot mirror GTK: a selection, a hidden text or a scaled display.
/// </summary>
[Gtk.CssName("entry")]
sealed class RasterEntry : Gtk.Entry
{
	const string TextClass = "wpf-raster-text";
	const uint ProviderPriority = 800;
	const int PangoScale = 1024;

	Gtk.Widget? _text;
	Gtk.Label? _placeholder;
	Gtk.CssProvider? _provider;
	Gdk.RGBA _providerColor;
	bool _active;

	internal RasterEntry()
	{
		Name = "GtkRasterEntry";
		AddNotification("selection-bound", (_, _) => Sync());
		AddNotification("cursor-position", (_, _) => Sync());
		AddNotification("scroll-offset", (_, _) => Sync());
		AddNotification("visibility", (_, _) => Sync());
		AddNotification("sensitive", (_, _) => Sync());
		Changed += (_, _) => Sync();
	}

	// GtkEntry's children are its GtkText (which holds the placeholder) and the icons.
	bool FindParts()
	{
		if (_text != null) return true;
		for (var child = FirstChild; child != null; child = child.NextSibling)
		{
			if (child.CssName != "text") continue;
			_text = child;
			for (var part = child.FirstChild; part != null; part = part.NextSibling)
				if (part is Gtk.Label label) _placeholder = label;
			return true;
		}
		return false;
	}

	internal bool IsRastering => _active;

	bool HasSelection => SelectionBound != CursorPosition;

	// Whether the raster can reproduce what GtkText draws now.
	bool CanRaster()
	{
		if (WpfTextRaster.StockOnly || !FindParts() || !Visibility || HasSelection || ScaleFactor != 1)
			return false;
		return _text!.Width > 0 && _text.Height > 0;
	}

	void Sync()
	{
		bool want = CanRaster();
		if (want == _active && (!want || ColorUnchanged())) return;
		_active = want;
		if (want)
		{
			var color = StyleColor;
			if (_provider == null)
			{
				_provider = new Gtk.CssProvider();
				_text!.StyleContext.AddProvider(_provider, ProviderPriority);
			}
			_provider.LoadFromData("text." + TextClass + " { color: transparent; caret-color: rgba(" +
				(int)Math.Round(color.Red * 255) + ", " + (int)Math.Round(color.Green * 255) + ", " +
				(int)Math.Round(color.Blue * 255) + ", " + color.Alpha.ToString("0.###", Globalization.CultureInfo.InvariantCulture) +
				"); }");
			_providerColor = color;
			_text!.AddCssClass(TextClass);
		}
		else if (_text != null)
			_text.RemoveCssClass(TextClass);
		if (_placeholder != null) _placeholder.Opacity = want ? 0 : 1;
		QueueDraw();
	}

	bool ColorUnchanged()
	{
		var c = StyleColor;
		return c.Red == _providerColor.Red && c.Green == _providerColor.Green && c.Blue == _providerColor.Blue &&
			c.Alpha == _providerColor.Alpha;
	}

	protected override void OnSnapshot(Gtk.Snapshot snapshot)
	{
		// The style of this frame is the one the last Sync applied; a stale state is corrected for the next frame.
		bool active = _active;
		Sync();
		if (active && FindParts()) PaintText(snapshot);
		base.OnSnapshot(snapshot);
	}

	void PaintText(Gtk.Snapshot snapshot)
	{
		var text = _text!;
		if (!text.TranslateCoordinates(this, 0, 0, out double tx, out double ty)) return;
		var backdrop = WpfTextBackdrop.Resolve(text);
		int width = text.Width, height = text.Height;
		var color = StyleColor;
		snapshot.Save();
		snapshot.Translate(new Graphene.Point().Init((float)tx, (float)ty));
		using (var clip = Graphene.Rect.Alloc())
		{
			clip.Init(0, 0, width, height);
			snapshot.PushClip(clip);
		}
		string value = Text ?? string.Empty;
		if (value.Length > 0)
		{
			using var layout = text.CreatePangoLayout(value);
			layout.SingleParagraphMode = true;
			if (color.Alpha > 0f)
				WpfTextRaster.Paint(snapshot, layout, width, height, -ScrollOffset, LayoutTop(text, layout), color, backdrop);
		}
		else if (_placeholder != null && _placeholder.Text.Length > 0 && _placeholder.TranslateCoordinates(text, 0, 0, out double px, out double py))
		{
			var placeholderColor = _placeholder.StyleColor;
			_placeholder.GetLayoutOffsets(out int dx, out int dy);
			if (placeholderColor.Alpha > 0f)
				WpfTextRaster.Paint(snapshot, _placeholder.Layout, width, height, px + dx, py + dy, placeholderColor, backdrop);
		}
		snapshot.Pop();
		snapshot.Restore();
	}

	// GtkText's gtk_text_get_layout_position: the line is centred on the font's ascent and descent (or hangs from the
	// allocated baseline), then kept inside the area.
	static double LayoutTop(Gtk.Widget text, Pango.Layout layout)
	{
		var context = text.PangoContext;
		var metrics = context.GetMetrics(context.FontDescription, context.Language);
		int ascent = metrics.Ascent, descent = metrics.Descent;
		int area = text.Height * PangoScale;
		var ink = new Pango.Rectangle();
		var logical = new Pango.Rectangle();
		layout.GetLine(0).GetExtents(ref ink, ref logical);
		int baseline = text.AllocatedBaseline;
		int y = baseline < 0
			? (area - ascent - descent) / 2 + ascent + logical.Y
			: PangoScale * baseline - layout.Baseline + logical.Y;
		if (logical.Height > area) y = (area - logical.Height) / 2;
		else if (y < 0) y = 0;
		else if (y + logical.Height > area) y = area - logical.Height;
		return y / PangoScale;
	}
}
