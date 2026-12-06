using System;
using System.Numerics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>What an <see cref="DropShadow"/> of a <see cref="SpriteVisual"/> takes its shape from.</summary>
public enum CompositionDropShadowSourcePolicy
{
	Default = 0,
	InheritFromVisualContent = 1,
}

/// <summary>Base of the shadows a <see cref="SpriteVisual"/> or <see cref="LayerVisual"/> can cast.</summary>
public class CompositionShadow : CompositionObject
{
	internal CompositionShadow(Compositor compositor) : base(compositor)
	{
	}
}

/// <summary>
/// A blurred, offset, tinted copy of the shape of a visual, drawn under it. The shadow is the alpha of its source
/// blurred with a Gaussian of standard deviation <see cref="BlurRadius"/> / 2 (three box passes), tinted with
/// <see cref="Color"/> and drawn at <see cref="Offset"/> with <see cref="Opacity"/> times the alpha of the colour.
/// The source is, on a <see cref="SpriteVisual"/>: the alpha of <see cref="Mask"/> when set, else the rectangle of the
/// visual's size (<see cref="CompositionDropShadowSourcePolicy.Default"/>) or the alpha of its brush
/// (<see cref="CompositionDropShadowSourcePolicy.InheritFromVisualContent"/>). On a <see cref="LayerVisual"/> it is the
/// alpha of the rendered children, or of <see cref="Mask"/> when set; <see cref="SourcePolicy"/> does not change that.
/// <see cref="BlurRadius"/> defaults to 9 (0 gives a hard edge). Fallbacks: the shadow is clipped to the visual's
/// size grown by the blur extent; the Z of <see cref="Offset"/> is stored and not drawn.
/// </summary>
public sealed class DropShadow : CompositionShadow
{
	internal DropShadow(Compositor compositor) : base(compositor)
	{
		Define("BlurRadius", 9f);
		Define("Color", Color.FromArgb(255, 0, 0, 0));
		Define("Mask", null);
		Define("Offset", Vector3.Zero);
		Define("Opacity", 1f);
		Define("SourcePolicy", CompositionDropShadowSourcePolicy.Default);
	}

	public float BlurRadius { get => Get<float>("BlurRadius"); set => Set("BlurRadius", value); }

	public Color Color { get => Get<Color>("Color"); set => Set("Color", value); }

	public CompositionBrush Mask { get => Get<CompositionBrush>("Mask"); set => Set("Mask", value); }

	public Vector3 Offset { get => Get<Vector3>("Offset"); set => Set("Offset", value); }

	public float Opacity { get => Get<float>("Opacity"); set => Set("Opacity", value); }

	public CompositionDropShadowSourcePolicy SourcePolicy
	{
		get => Get<CompositionDropShadowSourcePolicy>("SourcePolicy");
		set => Set("SourcePolicy", value);
	}
}

/// <summary>
/// A visual that renders its children into one layer, so a <see cref="Shadow"/> follows the combined shape of the
/// children. <see cref="Effect"/> runs the children through an effect brush (see <see cref="CompositionEffectBrush"/>).
/// </summary>
public sealed class LayerVisual : ContainerVisual
{
	internal LayerVisual(Compositor compositor) : base(compositor)
	{
		Define("Effect", null);
		Define("Shadow", null);
	}

	/// <summary>
	/// The effect the children go through: each source parameter without a brush shows the rendered children.
	/// </summary>
	public CompositionEffectBrush Effect { get => Get<CompositionEffectBrush>("Effect"); set => Set("Effect", value); }

	public CompositionShadow Shadow { get => Get<CompositionShadow>("Shadow"); set => Set("Shadow", value); }
}

public sealed partial class Compositor
{
	public DropShadow CreateDropShadow() => new DropShadow(this);

	public LayerVisual CreateLayerVisual() => new LayerVisual(this);
}
