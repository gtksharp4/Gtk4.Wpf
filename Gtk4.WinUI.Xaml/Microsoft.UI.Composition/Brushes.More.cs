using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>
/// A gradient that radiates from <see cref="GradientOriginOffset"/> (relative to the ellipse centre) to the ellipse
/// of <see cref="EllipseCenter"/> and <see cref="EllipseRadius"/>. The points are pixels of the painted area, or
/// fractions of its size with <see cref="CompositionMappingMode.Relative"/>. The origin is kept inside the ellipse.
/// A zero radius paints the colour of the last stop. As on the other gradients the transform properties are stored and
/// not applied.
/// </summary>
public sealed class CompositionRadialGradientBrush : CompositionGradientBrush
{
	internal CompositionRadialGradientBrush(Compositor compositor) : base(compositor)
	{
		Define("EllipseCenter", Vector2.Zero);
		Define("EllipseRadius", Vector2.Zero);
		Define("GradientOriginOffset", Vector2.Zero);
	}

	public Vector2 EllipseCenter { get => Get<Vector2>("EllipseCenter"); set => Set("EllipseCenter", value); }

	public Vector2 EllipseRadius { get => Get<Vector2>("EllipseRadius"); set => Set("EllipseRadius", value); }

	public Vector2 GradientOriginOffset
	{
		get => Get<Vector2>("GradientOriginOffset");
		set => Set("GradientOriginOffset", value);
	}
}

/// <summary>
/// Stretches <see cref="Source"/> over the painted area in nine parts: the four corners keep their size (the insets
/// times their scales), the edges stretch along one axis and the centre along both. The insets are in pixels of the
/// source (the image of a surface brush, or the painted area for any other source); an inset scale multiplies the
/// inset on the destination, 1 by default. <see cref="IsCenterHollow"/> leaves the centre out. When the corners do
/// not fit the area they shrink in proportion. The parts are sampled bilinearly, so
/// a pixel next to a boundary between two parts of the source blends with its neighbour.
/// </summary>
public sealed class CompositionNineGridBrush : CompositionBrush
{
	internal CompositionNineGridBrush(Compositor compositor) : base(compositor)
	{
		Define("BottomInset", 0f);
		Define("BottomInsetScale", 1f);
		Define("IsCenterHollow", false);
		Define("LeftInset", 0f);
		Define("LeftInsetScale", 1f);
		Define("RightInset", 0f);
		Define("RightInsetScale", 1f);
		Define("Source", null);
		Define("TopInset", 0f);
		Define("TopInsetScale", 1f);
	}

	public float BottomInset { get => Get<float>("BottomInset"); set => Set("BottomInset", value); }

	public float BottomInsetScale { get => Get<float>("BottomInsetScale"); set => Set("BottomInsetScale", value); }

	public bool IsCenterHollow { get => Get<bool>("IsCenterHollow"); set => Set("IsCenterHollow", value); }

	public float LeftInset { get => Get<float>("LeftInset"); set => Set("LeftInset", value); }

	public float LeftInsetScale { get => Get<float>("LeftInsetScale"); set => Set("LeftInsetScale", value); }

	public float RightInset { get => Get<float>("RightInset"); set => Set("RightInset", value); }

	public float RightInsetScale { get => Get<float>("RightInsetScale"); set => Set("RightInsetScale", value); }

	public CompositionBrush Source { get => Get<CompositionBrush>("Source"); set => Set("Source", value); }

	public float TopInset { get => Get<float>("TopInset"); set => Set("TopInset", value); }

	public float TopInsetScale { get => Get<float>("TopInsetScale"); set => Set("TopInsetScale", value); }

	public void SetInsets(float inset) => SetInsets(inset, inset, inset, inset);

	public void SetInsets(float left, float top, float right, float bottom)
	{
		LeftInset = left;
		TopInset = top;
		RightInset = right;
		BottomInset = bottom;
	}

	public void SetInsetScales(float scale) => SetInsetScales(scale, scale, scale, scale);

	public void SetInsetScales(float left, float top, float right, float bottom)
	{
		LeftInsetScale = left;
		TopInsetScale = top;
		RightInsetScale = right;
		BottomInsetScale = bottom;
	}
}

public sealed partial class Compositor
{
	public CompositionRadialGradientBrush CreateRadialGradientBrush() => new CompositionRadialGradientBrush(this);

	public CompositionNineGridBrush CreateNineGridBrush() => new CompositionNineGridBrush(this);

	public RedirectVisual CreateRedirectVisual() => new RedirectVisual(this);

	public RedirectVisual CreateRedirectVisual(Visual source)
	{
		var visual = new RedirectVisual(this);
		visual.Source = source;
		return visual;
	}
}

/// <summary>
/// A visual that draws the visual tree of <see cref="Source"/> in its place, under its own children. As with a
/// <see cref="CompositionVisualSurface"/> the source is drawn without its own Offset and anchor (its rotation, scale
/// and clip are kept); the source stays where it is in its own tree and follows its changes. A source that contains
/// this visual is not drawn.
/// </summary>
public sealed class RedirectVisual : ContainerVisual
{
	internal RedirectVisual(Compositor compositor) : base(compositor)
	{
		Define("Source", null);
	}

	public Visual Source { get => Get<Visual>("Source"); set => Set("Source", value); }
}
