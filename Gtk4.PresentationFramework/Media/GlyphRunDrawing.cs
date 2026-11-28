namespace System.Windows.Media;

/// <summary>A drawing that paints a <see cref="Media.GlyphRun"/>. Mirrors WPF <c>GlyphRunDrawing</c>.</summary>
public sealed class GlyphRunDrawing : Drawing
{
	/// <summary>Identifies <see cref="ForegroundBrush"/>.</summary>
	public static readonly DependencyProperty ForegroundBrushProperty = DependencyProperty.Register(
		nameof(ForegroundBrush), typeof(Brush), typeof(GlyphRunDrawing), new PropertyMetadata(null));

	/// <summary>Identifies <see cref="GlyphRun"/>.</summary>
	public static readonly DependencyProperty GlyphRunProperty = DependencyProperty.Register(
		nameof(GlyphRun), typeof(GlyphRun), typeof(GlyphRunDrawing), new PropertyMetadata(null));

	/// <summary>Creates an empty drawing.</summary>
	public GlyphRunDrawing()
	{
	}

	/// <summary>
	/// Creates a drawing of <paramref name="glyphRun"/> painted with <paramref name="foregroundBrush"/>.
	/// </summary>
	public GlyphRunDrawing(Brush foregroundBrush, GlyphRun glyphRun)
	{
		ForegroundBrush = foregroundBrush;
		GlyphRun = glyphRun;
	}

	/// <summary>The brush the glyphs are painted with.</summary>
	public Brush? ForegroundBrush
	{
		get => (Brush?)GetValue(ForegroundBrushProperty);
		set => SetValue(ForegroundBrushProperty, value);
	}

	/// <summary>The glyphs to paint.</summary>
	public GlyphRun? GlyphRun
	{
		get => (GlyphRun?)GetValue(GlyphRunProperty);
		set => SetValue(GlyphRunProperty, value);
	}

	/// <inheritdoc/>
	public override Rect Bounds => GlyphRun?.ComputeAlignmentBox() ?? Rect.Empty;

	internal override void Draw(Cairo.Context cr)
	{
		var run = GlyphRun;
		if (run == null || run.Text.Length == 0)
			return;
		var text = DrawingContext.TextOf(run, ForegroundBrush, out Point origin);
		FormattedTextMetrics.Paint(cr, text, origin);
	}
}
