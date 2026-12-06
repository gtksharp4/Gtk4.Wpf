using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>Base of the transforms Composition objects can carry.</summary>
public class CompositionTransform : CompositionObject
{
	internal CompositionTransform(Compositor compositor) : base(compositor)
	{
	}
}

/// <summary>
/// Clips a visual to the rectangle Left, Top, Right, Bottom (in the visual's coordinates), each corner rounded by its
/// own elliptical radius. A radius larger than half the side is reduced so neighbouring corners do not overlap.
/// </summary>
public sealed class RectangleClip : CompositionClip
{
	internal RectangleClip(Compositor compositor, float left, float top, float right, float bottom,
		Vector2 topLeftRadius, Vector2 topRightRadius, Vector2 bottomRightRadius, Vector2 bottomLeftRadius)
		: base(compositor)
	{
		Define("Bottom", bottom);
		Define("BottomLeftRadius", bottomLeftRadius);
		Define("BottomRightRadius", bottomRightRadius);
		Define("Left", left);
		Define("Right", right);
		Define("Top", top);
		Define("TopLeftRadius", topLeftRadius);
		Define("TopRightRadius", topRightRadius);
	}

	public float Bottom { get => Get<float>("Bottom"); set => Set("Bottom", value); }

	public Vector2 BottomLeftRadius { get => Get<Vector2>("BottomLeftRadius"); set => Set("BottomLeftRadius", value); }

	public Vector2 BottomRightRadius
	{
		get => Get<Vector2>("BottomRightRadius");
		set => Set("BottomRightRadius", value);
	}

	public float Left { get => Get<float>("Left"); set => Set("Left", value); }

	public float Right { get => Get<float>("Right"); set => Set("Right", value); }

	public float Top { get => Get<float>("Top"); set => Set("Top", value); }

	public Vector2 TopLeftRadius { get => Get<Vector2>("TopLeftRadius"); set => Set("TopLeftRadius", value); }

	public Vector2 TopRightRadius { get => Get<Vector2>("TopRightRadius"); set => Set("TopRightRadius", value); }
}

/// <summary>
/// Clips a visual to the outline of a <see cref="CompositionGeometry"/>. When <see cref="ViewBox"/> is set it maps a
/// region of the geometry's space onto the visual, like the view box of a <see cref="ShapeVisual"/>. Fallback: the
/// geometry is filled with the non-zero rule and its trim properties are not applied; a path geometry over a source
/// the layer cannot read clips everything.
/// </summary>
public sealed class CompositionGeometricClip : CompositionClip
{
	internal CompositionGeometricClip(Compositor compositor, CompositionGeometry? geometry) : base(compositor)
	{
		Define("Geometry", null);
		Define("ViewBox", null);
		if (geometry != null)
			Assign("Geometry", geometry);
	}

	public CompositionGeometry Geometry { get => Get<CompositionGeometry>("Geometry"); set => Set("Geometry", value); }

	public CompositionViewBox ViewBox { get => Get<CompositionViewBox>("ViewBox"); set => Set("ViewBox", value); }
}

public sealed partial class Compositor
{
	static readonly Vector2 NoRadius = Vector2.Zero;

	public RectangleClip CreateRectangleClip() =>
		new RectangleClip(this, 0, 0, 0, 0, NoRadius, NoRadius, NoRadius, NoRadius);

	public RectangleClip CreateRectangleClip(float left, float top, float right, float bottom) =>
		new RectangleClip(this, left, top, right, bottom, NoRadius, NoRadius, NoRadius, NoRadius);

	public RectangleClip CreateRectangleClip(float left, float top, float right, float bottom, Vector2 topLeftRadius,
		Vector2 topRightRadius, Vector2 bottomRightRadius, Vector2 bottomLeftRadius) =>
		new RectangleClip(this, left, top, right, bottom, topLeftRadius, topRightRadius, bottomRightRadius,
			bottomLeftRadius);

	public CompositionGeometricClip CreateGeometricClip() => new CompositionGeometricClip(this, null);

	public CompositionGeometricClip CreateGeometricClip(CompositionGeometry geometry) =>
		new CompositionGeometricClip(this, geometry);
}
