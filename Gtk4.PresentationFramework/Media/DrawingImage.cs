namespace System.Windows.Media;

/// <summary>
/// An <see cref="ImageSource"/> that wraps a <see cref="Media.Drawing"/>.
/// Mirrors <c>System.Windows.Media.DrawingImage</c>.
/// </summary>
/// <remarks>
/// <b>Object-model only:</b> the <c>Image</c> control does not paint a <see cref="DrawingImage"/> yet.
/// </remarks>
public sealed class DrawingImage : ImageSource
{
	Drawing? _drawing;

	/// <summary>Creates an empty drawing image.</summary>
	public DrawingImage() { }

	/// <summary>Creates a drawing image over <paramref name="drawing"/>.</summary>
	public DrawingImage(Drawing? drawing) => _drawing = drawing;

	/// <summary>The drawing this image shows.</summary>
	/// <exception cref="InvalidOperationException">The image is frozen.</exception>
	public Drawing? Drawing
	{
		get => _drawing;
		set
		{
			ThrowIfFrozen();
			_drawing = value;
		}
	}

	/// <summary>The drawing's bounds width (0 for no drawing or empty bounds).</summary>
	public override double Width => _drawing == null || _drawing.Bounds.IsEmpty ? 0 : _drawing.Bounds.Width;

	/// <summary>The drawing's bounds height (0 for no drawing or empty bounds).</summary>
	public override double Height => _drawing == null || _drawing.Bounds.IsEmpty ? 0 : _drawing.Bounds.Height;

	/// <summary>Creates an unfrozen, independent copy of this image.</summary>
	public new DrawingImage Clone() => (DrawingImage)base.Clone();

	/// <summary>Creates an unfrozen, independent copy of this image using its current values.</summary>
	public new DrawingImage CloneCurrentValue() => (DrawingImage)base.CloneCurrentValue();

	/// <inheritdoc/>
	protected override Freezable CreateInstanceCore() => new DrawingImage(_drawing);
}
