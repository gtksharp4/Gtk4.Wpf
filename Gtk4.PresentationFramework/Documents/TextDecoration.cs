using System.Windows.Media;
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Specifies which part of a text line a decoration is applied to.</summary>
public enum TextDecorationLocation
{
	/// <summary>Underline — rendered below the text baseline.</summary>
	Underline,
	/// <summary>Strikethrough — rendered through the middle of the text.</summary>
	Strikethrough,
	/// <summary>Overline — rendered above the text.
	/// <para>Pango support: requires <c>overline</c> attribute (Pango ≥ 1.46 / GTK ≥ 4.0).
	/// Emitted as <c>overline="single"</c>; falls back to no decoration on older runtimes.</para>
	/// </summary>
	OverLine,
	/// <summary>Baseline — rendered at the text baseline.
	/// <para>Pango has no direct baseline decoration; this location is emitted as
	/// <c>underline="single"</c> as the closest available approximation.</para>
	/// </summary>
	Baseline,
}

/// <summary>The unit of a text decoration's offset or pen thickness.</summary>
public enum TextDecorationUnit
{
	/// <summary>The font's recommended value, scaled by the number given.</summary>
	FontRecommended,
	/// <summary>A multiple of the font rendering em size.</summary>
	FontRenderingEmSize,
	/// <summary>Device-independent pixels.</summary>
	Pixel,
}

/// <summary>
/// Describes a single text decoration (underline, strikethrough, etc.). Freezable as in WPF. The pen and offsets are
/// used by <see cref="Media.TextFormatting.TextLine"/>; the other renderers draw a decoration from its
/// <see cref="Location"/> alone.
/// </summary>
public sealed class TextDecoration : Animatable
{
	/// <summary>Identifies the Location property (default Underline).</summary>
	public static readonly DependencyProperty LocationProperty = DependencyProperty.Register(
		nameof(Location), typeof(TextDecorationLocation), typeof(TextDecoration),
		new PropertyMetadata(TextDecorationLocation.Underline));

	/// <summary>The part of the text line where the decoration appears.</summary>
	public TextDecorationLocation Location
	{
		get => (TextDecorationLocation)GetValue(LocationProperty)!;
		set => SetValue(LocationProperty, value);
	}

	/// <summary>Identifies the Pen property.</summary>
	public static readonly DependencyProperty PenProperty = DependencyProperty.Register(
		nameof(Pen), typeof(Pen), typeof(TextDecoration), new PropertyMetadata(null));

	/// <summary>Identifies the PenOffset property (default 0).</summary>
	public static readonly DependencyProperty PenOffsetProperty = DependencyProperty.Register(
		nameof(PenOffset), typeof(double), typeof(TextDecoration), new PropertyMetadata(0.0));

	/// <summary>Identifies the PenOffsetUnit property (default FontRecommended).</summary>
	public static readonly DependencyProperty PenOffsetUnitProperty = DependencyProperty.Register(
		nameof(PenOffsetUnit), typeof(TextDecorationUnit), typeof(TextDecoration),
		new PropertyMetadata(TextDecorationUnit.FontRecommended));

	/// <summary>Identifies the PenThicknessUnit property (default FontRecommended).</summary>
	public static readonly DependencyProperty PenThicknessUnitProperty = DependencyProperty.Register(
		nameof(PenThicknessUnit), typeof(TextDecorationUnit), typeof(TextDecoration),
		new PropertyMetadata(TextDecorationUnit.FontRecommended));

	/// <summary>The pen the decoration is drawn with; null draws it in the text's foreground.</summary>
	public Pen? Pen
	{
		get => (Pen?)GetValue(PenProperty);
		set => SetValue(PenProperty, value);
	}

	/// <summary>Distance of the decoration from its default position.</summary>
	public double PenOffset
	{
		get => (double)GetValue(PenOffsetProperty)!;
		set => SetValue(PenOffsetProperty, value);
	}

	/// <summary>The unit of <see cref="PenOffset"/>.</summary>
	public TextDecorationUnit PenOffsetUnit
	{
		get => (TextDecorationUnit)GetValue(PenOffsetUnitProperty)!;
		set => SetValue(PenOffsetUnitProperty, value);
	}

	/// <summary>The unit of the pen's thickness.</summary>
	public TextDecorationUnit PenThicknessUnit
	{
		get => (TextDecorationUnit)GetValue(PenThicknessUnitProperty)!;
		set => SetValue(PenThicknessUnitProperty, value);
	}

	/// <summary>Initialises a decoration at the specified <paramref name="location"/>.</summary>
	public TextDecoration(TextDecorationLocation location) =>
		Location = location;

	/// <summary>Initialises a decoration at <see cref="TextDecorationLocation.Underline"/>.</summary>
	public TextDecoration() { }

	/// <summary>Initialises a decoration with a location, pen and the units of its offset and thickness.</summary>
	public TextDecoration(TextDecorationLocation location, Pen pen, double penOffset,
		TextDecorationUnit penOffsetUnit, TextDecorationUnit penThicknessUnit)
	{
		Location = location;
		Pen = pen;
		PenOffset = penOffset;
		PenOffsetUnit = penOffsetUnit;
		PenThicknessUnit = penThicknessUnit;
	}

	/// <summary>Creates an unfrozen copy.</summary>
	public new TextDecoration Clone() => (TextDecoration)base.Clone();

	/// <inheritdoc/>
	protected override Freezable CreateInstanceCore() => new TextDecoration();
}
