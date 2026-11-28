namespace System.Windows.Media;

/// <summary>A drawing of formatted text, recorded when text is drawn into a <see cref="DrawingGroup"/>.</summary>
sealed class TextDrawing : Drawing
{
	FormattedText? _text;
	Point _origin;

	// Required by Freezable.CreateInstanceCore.
	public TextDrawing() { }

	internal TextDrawing(FormattedText text, Point origin)
	{
		_text = text;
		_origin = origin;
	}

	public override Rect Bounds => _text == null ? Rect.Empty : new Rect(_origin, FormattedTextMetrics.Measure(_text));

	internal override void Draw(Cairo.Context cr)
	{
		if (_text != null) FormattedTextMetrics.Paint(cr, _text, _origin);
	}

	protected override Freezable CreateInstanceCore() => new TextDrawing();

	protected override void CloneOverride(Freezable destination, bool currentValueOnly)
	{
		base.CloneOverride(destination, currentValueOnly);
		var copy = (TextDrawing)destination;
		copy._text = _text;
		copy._origin = _origin;
	}
}
