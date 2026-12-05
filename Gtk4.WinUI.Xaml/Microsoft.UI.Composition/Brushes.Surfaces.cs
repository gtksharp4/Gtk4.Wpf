using System;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>
/// Draws an <see cref="ICompositionSurface"/> (a loaded image or a visual surface) inside the area of the visual or
/// shape it paints. <see cref="Stretch"/> and the alignment ratios fit the image to that area first (default
/// <see cref="CompositionStretch.Fill"/>, centred); then <see cref="TransformMatrix"/>, <see cref="Scale"/> and
/// <see cref="RotationAngle"/> about <see cref="CenterPoint"/> and the placement at <see cref="Offset"/> less
/// <see cref="AnchorPoint"/> move that result. Outside the image the brush is transparent.
/// Fallback: <see cref="SnapToPixels"/> is stored and not applied; every interpolation mode other than
/// NearestNeighbor draws bilinear (there are no mip maps).
/// </summary>
public sealed class CompositionSurfaceBrush : CompositionBrush
{
	internal CompositionSurfaceBrush(Compositor compositor) : base(compositor)
	{
		Define("AnchorPoint", Vector2.Zero);
		Define("BitmapInterpolationMode", CompositionBitmapInterpolationMode.Linear);
		Define("CenterPoint", Vector2.Zero);
		Define("HorizontalAlignmentRatio", 0.5f);
		Define("Offset", Vector2.Zero);
		Define("RotationAngle", 0f);
		Define("Scale", Vector2.One);
		Define("SnapToPixels", false);
		Define("Stretch", CompositionStretch.Fill);
		Define("Surface", null);
		Define("TransformMatrix", Matrix3x2.Identity);
		Define("VerticalAlignmentRatio", 0.5f);
	}

	Action? _unhook;

	public Vector2 AnchorPoint { get => Get<Vector2>("AnchorPoint"); set => Set("AnchorPoint", value); }

	public CompositionBitmapInterpolationMode BitmapInterpolationMode
	{
		get => Get<CompositionBitmapInterpolationMode>("BitmapInterpolationMode");
		set => Set("BitmapInterpolationMode", value);
	}

	public Vector2 CenterPoint { get => Get<Vector2>("CenterPoint"); set => Set("CenterPoint", value); }

	public float HorizontalAlignmentRatio
	{
		get => Get<float>("HorizontalAlignmentRatio");
		set => Set("HorizontalAlignmentRatio", value);
	}

	public Vector2 Offset { get => Get<Vector2>("Offset"); set => Set("Offset", value); }

	public float RotationAngle { get => Get<float>("RotationAngle"); set => Set("RotationAngle", value); }

	public float RotationAngleInDegrees
	{
		get => RotationAngle * 180f / (float)Math.PI;
		set => RotationAngle = value * (float)Math.PI / 180f;
	}

	public Vector2 Scale { get => Get<Vector2>("Scale"); set => Set("Scale", value); }

	public bool SnapToPixels { get => Get<bool>("SnapToPixels"); set => Set("SnapToPixels", value); }

	public CompositionStretch Stretch { get => Get<CompositionStretch>("Stretch"); set => Set("Stretch", value); }

	/// <summary>The image to draw. A surface that is still loading draws nothing and repaints once it is ready.</summary>
	public ICompositionSurface Surface
	{
		get => Get<ICompositionSurface>("Surface");
		set
		{
			if (ReferenceEquals(value, Surface))
				return;
			_unhook?.Invoke();
			_unhook = null;
			if (value is ISurfacePixels pixels)
			{
				Action changed = Invalidate;
				pixels.PixelsChanged += changed;
				_unhook = () => pixels.PixelsChanged -= changed;
			}
			Set("Surface", value);
		}
	}

	public Matrix3x2 TransformMatrix { get => Get<Matrix3x2>("TransformMatrix"); set => Set("TransformMatrix", value); }

	public float VerticalAlignmentRatio
	{
		get => Get<float>("VerticalAlignmentRatio");
		set => Set("VerticalAlignmentRatio", value);
	}
}

/// <summary>
/// Paints <see cref="Source"/> where <see cref="Mask"/> has alpha: the result's alpha is the source's times the
/// mask's. Any brush the layer draws can be either; the mask's colour is not used, only its alpha.
/// </summary>
public sealed class CompositionMaskBrush : CompositionBrush
{
	internal CompositionMaskBrush(Compositor compositor) : base(compositor)
	{
		Define("Mask", null);
		Define("Source", null);
	}

	public CompositionBrush Mask { get => Get<CompositionBrush>("Mask"); set => Set("Mask", value); }

	public CompositionBrush Source { get => Get<CompositionBrush>("Source"); set => Set("Source", value); }
}
