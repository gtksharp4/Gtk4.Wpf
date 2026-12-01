namespace System.Windows.Controls;

/// <summary>
/// The DatePicker's root box. It paints WPF's Aero2 chrome itself (the stepped 1 px border gradient and the white
/// text-box fill, whose right edges sit on the fractional x of WPF's unrounded width) and the calendar button's art,
/// which CSS cannot do: GTK allocates whole pixels, WPF measures the text by its fractional advance.
/// </summary>
sealed class DatePickerBox : Gtk.Box
{
	// The template's border: 1 px, then 2 px of padding; the text box ends before the 20 px button and its 3 px margins.
	internal const double Border = 1, Padding = 2, ButtonWidth = 20, ButtonSlot = ButtonWidth + 6;

	// The border brush, top to bottom (the template runs it from the bottom): a hard step at 62.5 % of the height.
	static readonly (double Offset, int Rgb)[] BorderStops =
	{
		(0, 0x617584), (0.625, 0x718597), (0.625, 0x8399A9), (1, 0xA3AEB9),
	};

	readonly Func<double> _rightDeficit;
	readonly Func<bool> _hasText;

	internal DatePickerBox(Func<double> rightDeficit, Func<bool> hasText) : base(Gtk.Orientation.Horizontal, 0)
	{
		_rightDeficit = rightDeficit;
		_hasText = hasText;
		Name = "GtkDatePickerBox";
	}

	const int Inset = 3;

	internal int AllocatedBoxWidth => Width + 2 * Inset;

	protected override void OnSnapshot(Gtk.Snapshot snapshot)
	{
		// GTK reports the content size and the snapshot origin is the content box: the border box starts at (-3, -3).
		int w = AllocatedBoxWidth, h = Height + 2 * Inset;
		if (w <= 0 || h <= 0)
		{
			base.OnSnapshot(snapshot);
			return;
		}
		double right = w - Math.Min(Math.Max(_rightDeficit(), 0), 0.999);
		snapshot.RenderBackground(StyleContext, -Inset, -Inset, w, h);
		using (var rect = Graphene.Rect.Alloc())
		{
			rect.Init(-Inset, -Inset, w, h);
			using var cr = snapshot.AppendCairo(rect);
			cr.Translate(-Inset, -Inset);
			PaintChrome(cr, right, h, _hasText() ? 3 : 2);
		}
		for (var child = FirstChild; child != null; child = child.NextSibling) SnapshotChild(child, snapshot);
		using (var rect = Graphene.Rect.Alloc())
		{
			rect.Init(-Inset, -Inset, w, h);
			using var cr = snapshot.AppendCairo(rect);
			cr.Translate(-Inset, -Inset);
			// The 19 px drawing is centred in the 20 px button, which ends 3 px of margin, 2 of padding and the border
			// before the right edge; it sits one pixel down in its row.
			double button = right - Border - Padding - 3 - ButtonWidth;
			DatePickerButtonArt.Paint(cr, button + (ButtonWidth - DatePickerButtonArt.Width) / 2.0,
				Border + Padding + 1);
		}
	}

	/// <summary>
	/// Paints the border and the text-box fill of a picker whose outer box is <paramref name="width"/> by
	/// <paramref name="height"/> at the origin. The white of the text box is laid <paramref name="whiteLayers"/> times:
	/// the template stacks its background and one or two white borders on that edge, and WPF's antialiased edge
	/// coverage compounds with each.
	/// </summary>
	internal static void PaintChrome(Cairo.Context cr, double width, double height, int whiteLayers)
	{
		double inset = Border + Padding;
		cr.SetSourceRGB(1, 1, 1);
		for (int i = 0; i < whiteLayers; i++)
		{
			cr.Rectangle(inset, inset, width - inset - inset - ButtonSlot, height - 2 * inset);
			cr.Fill();
		}

		using var gradient = new Cairo.LinearGradient(0, 0, 0, height);
		foreach (var (offset, rgb) in BorderStops)
			gradient.AddColorStop(offset, new Cairo.Color(
				((rgb >> 16) & 0xFF) / 255.0, ((rgb >> 8) & 0xFF) / 255.0, (rgb & 0xFF) / 255.0, 1));
		cr.SetSource(gradient);
		cr.FillRule = Cairo.FillRule.EvenOdd;
		cr.Rectangle(0, 0, width, height);
		cr.Rectangle(Border, Border, width - 2 * Border, height - 2 * Border);
		cr.Fill();
		cr.FillRule = Cairo.FillRule.Winding;
	}
}
